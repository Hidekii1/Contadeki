using System.Drawing.Printing;
using Contadeki.Models;

namespace Contadeki;

internal sealed class ImpresionFactura
{
    private readonly Factura _factura;
    private readonly List<FilaFactura> _filas;
    private readonly FilaFactura _cabeceraTabla;
    private int _indice;
    private int _pagina;
    private string[]? _continuacion;

    internal ImpresionFactura(Factura factura, string entorno)
    {
        _factura = factura;
        _filas = PlantillaFactura.Filas(factura, entorno).ToList();
        _cabeceraTabla = _filas.Single(f => f.Tipo == TipoFila.Columnas);

        // Conserva también los datos de detalle que figuraban en la impresión anterior.
        var detalles = new List<string>();
        void Agregar(string etiqueta, string? valor)
        {
            if (!string.IsNullOrWhiteSpace(valor)) detalles.Add($"{etiqueta}: {valor}");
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

    internal static PrintDocument CrearDocumento(Factura factura, string entorno)
    {
        var documento = new PrintDocument { DocumentName = $"Factura #{factura.Id}", OriginAtMargins = true };
        documento.DefaultPageSettings.Margins = new Margins(60, 60, 55, 55);
        ImpresionFactura? impresion = null;
        documento.BeginPrint += (_, _) => impresion = new ImpresionFactura(factura, entorno);
        documento.PrintPage += (_, pagina) =>
        {
            var g = pagina.Graphics ?? throw new InvalidOperationException("No se pudo preparar la página.");
            pagina.HasMorePages = impresion!.DibujarPagina(g, pagina.MarginBounds.Size);
        };
        return documento;
    }

    internal bool DibujarPagina(Graphics g, SizeF area)
    {
        const float margen = 6;
        if (area.Width < 220 || area.Height < 140)
            throw new InvalidOperationException("El área imprimible es demasiado pequeña para la factura.");

        using var normal = new Font("Segoe UI", 10);
        using var negrita = new Font(normal, FontStyle.Bold);
        using var grande = new Font(normal.FontFamily, 17, FontStyle.Bold);
        using var tinta = new SolidBrush(Interfaz.Tinta);
        using var suave = new SolidBrush(Interfaz.Fondo);
        using var insignia = new SolidBrush(PlantillaFactura.FondoEstado(_factura));
        using var borde = new Pen(Color.FromArgb(195, 207, 210), 0.8f);
        using var formato = new StringFormat { FormatFlags = StringFormatFlags.LineLimit };
        using var derecha = new StringFormat(formato) { Alignment = StringAlignment.Far };

        g.DrawString($"Factura #{_factura.Id}", negrita, tinta, PointF.Empty);
        g.DrawString($"Página {++_pagina}", normal, tinta, new RectangleF(0, 0, area.Width, 30), derecha);
        float y = 33;
        if (_filas[_indice].Tipo == TipoFila.Concepto)
            DibujarFila(_cabeceraTabla, _cabeceraTabla.Celdas, true, out _);
        var inicio = y;
        while (_indice < _filas.Count)
        {
            var fila = _filas[_indice];
            if (fila.Tipo == TipoFila.Columnas && area.Height - y < 72 && y > inicio) return true;
            if (!DibujarFila(fila, _continuacion ?? fila.Celdas, y == inicio, out var resto)) return true;
            _continuacion = resto;
            if (resto is not null) return true;
            _indice++;
        }
        return false;

        bool DibujarFila(FilaFactura fila, string[] textos, bool permitirCorte, out string[]? resto)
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
            var disponible = area.Height - y - margen * 2;
            if (disponible < 1) return false;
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
                float ancho = area.Width * proporciones[i] - margen * 2;
                var tam = g.MeasureString(textos[i], fuentes[i], new SizeF(ancho, disponible), formato, out caracteres[i], out _);
                alto = Math.Max(alto, tam.Height);
                if (caracteres[i] < textos[i].Length)
                {
                    if (!permitirCorte) return false;
                    if (caracteres[i] == 0) throw new InvalidOperationException("La página no tiene espacio para una línea de texto.");
                    resto ??= new string[textos.Length];
                }
            }

            alto += margen * 2;
            float x = 0;
            if (tipo == TipoFila.Destinatario) g.DrawLine(borde, 0, y, area.Width, y);
            for (int i = 0; i < textos.Length; i++)
            {
                var ancho = area.Width * proporciones[i];
                var caja = new RectangleF(x, y, ancho, alto);
                if (tipo is TipoFila.Columnas or TipoFila.Notas) g.FillRectangle(suave, caja);
                if (tabla) g.DrawRectangle(borde, caja.X, caja.Y, caja.Width, caja.Height);
                var texto = textos[i][..caracteres[i]];
                if (tipo == TipoFila.Titulo && i == 1)
                {
                    var medida = g.MeasureString(texto, fuentes[i], (int)(ancho - margen * 2));
                    var anchoEstado = Math.Min(ancho, medida.Width + margen * 2);
                    g.FillRectangle(insignia, caja.Right - anchoEstado, caja.Top, anchoEstado, medida.Height + margen * 2);
                }
                caja.Inflate(-margen, -margen);
                g.DrawString(texto, fuentes[i], tinta, caja, i == 0 ? formato : derecha);
                if (resto is not null) resto[i] = textos[i][caracteres[i]..];
                x += ancho;
            }
            y += alto + (tabla ? 0 : 6);
            return true;
        }
    }
}
