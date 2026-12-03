using System.Drawing.Printing;
using Contadeki.Models;

namespace Contadeki;

internal sealed class ImpresionFactura
{
    private readonly Factura _factura;
    private readonly Image? _logo;
    private readonly List<FilaFactura> _filas;
    private readonly FilaFactura _cabeceraTabla;
    private int _indice;
    private int _pagina;
    private string[]? _continuacion;

    internal ImpresionFactura(Factura factura, string entorno, Image? logo = null)
    {
        _factura = factura;
        _logo = logo;
        _filas = PlantillaFactura.GenerarFilas(factura, entorno).ToList();
        _cabeceraTabla = _filas.Single(fila => fila.Tipo == TipoFila.Columnas);

        // Conserva también los datos de detalle que figuraban en la impresión anterior.
        var detalles = new List<string>();
        void Agregar(string etiqueta, string? valor)
        {
            if (!string.IsNullOrWhiteSpace(valor))
            {
                detalles.Add($"{etiqueta}: {valor}");
            }
        }
        Agregar("Teléfono 1", factura.Telefono1);
        Agregar("Teléfono 2", factura.Telefono2);
        Agregar("Salida", factura.FechaSalida.ToString("dd/MM/yyyy"));
        Agregar("Nº de albarán", factura.NumeroAlbaran);
        Agregar("Marca", factura.Marca);
        Agregar("Modelo", factura.Modelo);
        Agregar("Observaciones", factura.SintomasObservados);
        _filas.Add(new(TipoFila.Texto, string.Join(Environment.NewLine, detalles)));
    }

    internal static PrintDocument CrearDocumento(Factura factura, string entorno, Image? logo = null)
    {
        var documento = new PrintDocument
        {
            DocumentName = $"Factura #{factura.Id}"
        };
        documento.DefaultPageSettings.Margins = new Margins(15, 15, 15, 15);
        ImpresionFactura? impresion = null;
        documento.BeginPrint += (_, _) => impresion = new ImpresionFactura(factura, entorno, logo);
        documento.PrintPage += (_, pagina) =>
        {
            var graficos = pagina.Graphics ?? throw new InvalidOperationException("No se pudo preparar la página.");
            var imprimible = pagina.PageSettings.PrintableArea;
            var area = RectangleF.Intersect(imprimible, pagina.MarginBounds);
            // La vista previa empieza en el borde del papel y la impresora en su primer punto imprimible.
            bool previa = documento.PrintController.IsPreview;
            if (previa)
            {
                graficos.FillRectangle(Brushes.White, pagina.PageBounds);
            }

            graficos.TranslateTransform(area.X - (previa ? 0 : imprimible.X), area.Y - (previa ? 0 : imprimible.Y));
            pagina.HasMorePages = impresion!.DibujarPagina(graficos, area.Size);
        };
        return documento;
    }

    internal bool DibujarPagina(Graphics graficos, SizeF area)
    {
        const float Margen = 6;
        if (area.Width < 220 || area.Height < 140)
        {
            throw new InvalidOperationException("El área imprimible es demasiado pequeña para la factura.");
        }

        using var normal = new Font("Segoe UI", 10);
        using var negrita = new Font(normal, FontStyle.Bold);
        using var grande = new Font(normal.FontFamily, 17, FontStyle.Bold);
        using var tinta = new SolidBrush(Color.FromArgb(25, 50, 67));
        using var suave = new SolidBrush(Color.FromArgb(239, 244, 246));
        using var insignia = new SolidBrush(PlantillaFactura.ObtenerFondoEstado(_factura));
        using var borde = new Pen(Color.FromArgb(195, 207, 210), 0.8f);
        using var formato = new StringFormat
        {
            FormatFlags = StringFormatFlags.LineLimit
        };
        using var derecha = new StringFormat(formato)
        {
            Alignment = StringAlignment.Far
        };

        graficos.DrawString($"Factura #{_factura.Id}", negrita, tinta, PointF.Empty);
        graficos.DrawString($"Página {++_pagina}", normal, tinta, new RectangleF(0, 0, area.Width, 30), derecha);
        float y = 33;
        if (_pagina == 1 && _logo is not null)
        {
            float escala = Math.Min(area.Width * 0.32f / _logo.Width, Math.Min(65, area.Height * 0.12f) / _logo.Height);
            graficos.DrawImage(_logo, 0, y, _logo.Width * escala, _logo.Height * escala);
            y += _logo.Height * escala + Margen;
        }
        if (_filas[_indice].Tipo == TipoFila.Concepto)
        {
            DibujarFila(_cabeceraTabla, _cabeceraTabla.Celdas, true, out _);
        }

        var inicio = y;
        while (_indice < _filas.Count)
        {
            var fila = _filas[_indice];
            if (fila.Tipo == TipoFila.Importe && _filas[_indice - 1].Tipo != TipoFila.Importe && _continuacion is null)
            {
                // Alinea el resumen al pie si cabe entero junto con las notas y el detalle.
                float antes = y;
                bool cabe = true;
                for (int i = _indice; cabe && i < _filas.Count; i++)
                {
                    cabe = DibujarFila(_filas[i], _filas[i].Celdas, false, out _, medir: true);
                }

                float hueco = area.Height - y;
                y = antes + (cabe ? Math.Max(0, hueco - 1) : 0);
            }
            if (fila.Tipo == TipoFila.Columnas && area.Height - y < 72 && y > inicio)
            {
                return true;
            }

            if (!DibujarFila(fila, _continuacion ?? fila.Celdas, y == inicio, out var resto))
            {
                return true;
            }

            _continuacion = resto;
            if (resto is not null)
            {
                return true;
            }

            _indice++;
        }
        return false;

        bool DibujarFila(FilaFactura fila, string[] textos, bool permitirCorte, out string[]? resto, bool medir = false)
        {
            resto = null;
            var tipo = fila.Tipo;
            bool tabla = tipo is TipoFila.Concepto or TipoFila.Columnas;
            float[] proporciones = textos.Length switch
            {
                4 => [0.52f, 0.10f, 0.18f, 0.20f],
                2 => [0.60f, 0.40f],
                _ => [1f]
            };
            var disponible = area.Height - y - Margen * 2;
            if (disponible < 1)
            {
                return false;
            }

            var fuentes = new Font[textos.Length];
            var caracteres = new int[textos.Length];
            float alto = 0;
            for (int i = 0; i < textos.Length; i++)
            {
                fuentes[i] = (tipo, i) switch
                {
                    (TipoFila.Titulo, 0) or (TipoFila.Total, 1) => grande,
                    (TipoFila.Titulo or TipoFila.Total or TipoFila.Columnas, _) => negrita,
                    _ => normal
                };
                float ancho = area.Width * proporciones[i] - Margen * 2;
                var medidaTexto = graficos.MeasureString(textos[i], fuentes[i], new SizeF(ancho, disponible), formato, out caracteres[i], out _);
                alto = Math.Max(alto, medidaTexto.Height);
                if (caracteres[i] < textos[i].Length)
                {
                    if (!permitirCorte)
                    {
                        return false;
                    }

                    if (caracteres[i] == 0)
                    {
                        throw new InvalidOperationException("La página no tiene espacio para una línea de texto.");
                    }

                    resto ??= new string[textos.Length];
                }
            }

            alto += Margen * 2;
            if (medir)
            {
                y += alto + (tabla ? 0 : 6);
                return true;
            }
            float x = 0;
            if (tipo == TipoFila.Destinatario)
            {
                graficos.DrawLine(borde, 0, y, area.Width, y);
            }

            for (int i = 0; i < textos.Length; i++)
            {
                var ancho = area.Width * proporciones[i];
                var caja = new RectangleF(x, y, ancho, alto);
                if (tipo is TipoFila.Columnas or TipoFila.Notas)
                {
                    graficos.FillRectangle(suave, caja);
                }

                if (tabla)
                {
                    graficos.DrawRectangle(borde, caja.X, caja.Y, caja.Width, caja.Height);
                }

                var texto = textos[i][..caracteres[i]];
                if (tipo == TipoFila.Titulo && i == 1)
                {
                    var medida = graficos.MeasureString(texto, fuentes[i], (int)(ancho - Margen * 2));
                    var anchoEstado = Math.Min(ancho, medida.Width + Margen * 2);
                    graficos.FillRectangle(insignia, caja.Right - anchoEstado, caja.Top, anchoEstado, medida.Height + Margen * 2);
                }
                caja.Inflate(-Margen, -Margen);
                graficos.DrawString(texto, fuentes[i], tinta, caja, i == 0 ? formato : derecha);
                if (resto is not null)
                {
                    resto[i] = textos[i][caracteres[i]..];
                }

                x += ancho;
            }
            y += alto + (tabla ? 0 : 6);
            return true;
        }
    }
}
