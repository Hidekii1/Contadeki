using System.Drawing.Printing;
using System.Runtime.InteropServices;
using System.Text;
using Contadeki.Models;

namespace Contadeki;

/// <summary>Muestra los datos guardados en una factura y permite imprimirlos.</summary>
public sealed class FormDetalleFactura : Form
{
    /// <summary>Inicializa el formulario de detalle de la factura.</summary>
    /// <param name="factura">La factura que se muestra.</param>
    public FormDetalleFactura(Factura factura) : this(factura, "")
    {
    }

    internal FormDetalleFactura(Factura factura, string entorno, byte[]? logo = null)
    {
        Text = $"Factura #{factura.Id}";
        ClientSize = new Size(560, 520);
        MinimumSize = new Size(360, 280);
        StartPosition = FormStartPosition.CenterParent;
        BackColor = Interfaz.Fondo;
        Padding = new Padding(12);
        var detalle = CrearDetalle(factura);
        Controls.Add(new TextBox
        {
            Multiline = true,
            ReadOnly = true,
            AccessibleName = "Detalle de la factura",
            BackColor = Interfaz.Papel,
            ScrollBars = ScrollBars.Vertical,
            Dock = DockStyle.Fill,
            Text = detalle
        });

        if (logo is not null)
        {
            var cabecera = LogoEmpresa.CrearVista(logo);
            cabecera.Dock = DockStyle.Top;
            Controls.Add(cabecera);
        }

        var imprimir = Interfaz.CrearBoton("Imprimir factura", true);
        imprimir.Dock = DockStyle.Bottom;
        imprimir.Click += (_, _) => Imprimir(this, factura, false, entorno, logo);
        Controls.Add(imprimir);
    }

    internal static void Imprimir(Form ventana, Factura factura, bool pdf, string entorno, byte[]? logo = null)
    {
        try
        {
            using var imagen = LogoEmpresa.Abrir(logo);
            using var documento = ImpresionFactura.CrearDocumento(factura, entorno, imagen);
            if (pdf)
            {
                documento.PrinterSettings.PrinterName = "Microsoft Print to PDF";
                if (!documento.PrinterSettings.IsValid)
                {
                    throw new InvalidOperationException("Activa Microsoft Print to PDF en las características de Windows.");
                }
            }
            else if (!VistaImpresion.Confirmar(ventana, documento))
            {
                return;
            }

            if (!pdf && !documento.PrinterSettings.PrintToFile)
            {
                documento.Print();
                return;
            }

            var extension = pdf || documento.PrinterSettings.PrinterName == "Microsoft Print to PDF" ? "pdf" : "prn";
            using var destino = new SaveFileDialog
            {
                Filter = extension == "pdf"
                ? "Documento PDF (*.pdf)|*.pdf" : "Archivo de impresión (*.prn)|*.prn",
                FileName = $"Factura-{factura.Id}.{extension}",
                DefaultExt = extension
            };
            if (destino.ShowDialog(ventana) != DialogResult.OK)
            {
                return;
            }

            var temporal = Path.Combine(Path.GetDirectoryName(destino.FileName)!, $"{Guid.NewGuid():N}.{extension}");
            try
            {
                documento.PrinterSettings.PrintToFile = true;
                documento.PrinterSettings.PrintFileName = temporal;
                documento.PrintController = new StandardPrintController();
                documento.Print();
                File.Move(temporal, destino.FileName, overwrite: true);
            }
            finally
            {
                File.Delete(temporal);
            }
        }
        catch (Exception error) when (error is InvalidPrinterException or ExternalException or InvalidOperationException or IOException or UnauthorizedAccessException)
        {
            MessageBox.Show(ventana, $"No se pudo generar el documento.\n{error.Message}",
                "Imprimir factura", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private static string CrearDetalle(Factura factura)
    {
        var detalle = new StringBuilder();
        AgregarSiTieneValor("Emisor", factura.Emisor);
        AgregarSiTieneValor("NIF del emisor", factura.NifEmisor);
        AgregarSiTieneValor("Dirección del emisor", factura.DireccionEmisor);
        detalle.AppendLine($"Cliente: {factura.Nombre}");
        detalle.AppendLine($"Dirección: {factura.Direccion}");
        detalle.AppendLine($"Teléfono 1: {factura.Telefono1}");
        detalle.AppendLine($"Teléfono 2: {factura.Telefono2}");
        detalle.AppendLine($"N.I.F.: {factura.Nif}");
        detalle.AppendLine($"Fecha entrada: {factura.FechaEntrada:dd/MM/yyyy}");
        detalle.AppendLine($"Fecha salida: {factura.FechaSalida:dd/MM/yyyy}");
        detalle.AppendLine($"Estado de cobro: {factura.EstadoCobro}");
        AgregarSiTieneValor("Vencimiento", factura.Vencimiento?.ToString("dd/MM/yyyy"));
        AgregarSiTieneValor("Nº de albarán", factura.NumeroAlbaran);
        AgregarSiTieneValor("Marca", factura.Marca);
        AgregarSiTieneValor("Modelo", factura.Modelo);
        AgregarSiTieneValor("Observaciones", factura.SintomasObservados);
        detalle.AppendLine();
        detalle.AppendLine("Líneas:");
        foreach (var linea in factura.Lineas)
        {
            detalle.AppendLine($"- {linea.Descripcion} | Cantidad: {linea.Cantidad} | Precio: {linea.Precio:C} | Subtotal: {linea.Importe:C}");
        }
        detalle.AppendLine();
        if (factura.ManoObra != 0)
        {
            detalle.AppendLine($"Mano de obra: {factura.ManoObra:C}");
        }

        if (factura.Material != 0)
        {
            detalle.AppendLine($"Material: {factura.Material:C}");
        }

        var (subtotal, iva, total) = factura.CalcularImportes();
        detalle.AppendLine($"Subtotal: {subtotal:C}");
        detalle.AppendLine($"IVA ({Factura.TasaIva * 100:0}%): {iva:C}");
        detalle.AppendLine($"Total: {total:C}");
        detalle.AppendLine();
        AgregarSiTieneValor("Notas", factura.Notas);
        AgregarSiTieneValor("Forma de pago", factura.FormaPago);
        AgregarSiTieneValor("IBAN", factura.Iban);
        return detalle.ToString();

        void AgregarSiTieneValor(string etiqueta, string? valor)
        {
            if (!string.IsNullOrWhiteSpace(valor))
            {
                detalle.AppendLine($"{etiqueta}: {valor}");
            }
        }
    }
}
