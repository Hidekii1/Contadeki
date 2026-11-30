using System.Drawing.Printing;
using System.Runtime.InteropServices;
using System.Text;
using Simafich2.Models;

namespace Simafich2;

/// <summary>Muestra los datos guardados en una factura y permite imprimirlos.</summary>
public sealed class FormDetalleFactura : Form
{
    /// <summary>Inicializa el formulario de detalle de la factura.</summary>
    /// <param name="factura">La factura que se muestra.</param>
    public FormDetalleFactura(Factura factura)
    {
        Text = $"Factura #{factura.Id}";
        Size = new Size(400, 500);
        var detalle = CrearDetalle(factura);
        Controls.Add(new TextBox
        {
            Multiline = true,
            ReadOnly = true,
            ScrollBars = ScrollBars.Vertical,
            Dock = DockStyle.Fill,
            Text = detalle
        });

        var imprimir = new Button { Text = "Imprimir factura", Dock = DockStyle.Bottom, AutoSize = true };
        imprimir.Click += (_, _) => ImprimirFactura(detalle);
        Controls.Add(imprimir);
    }

    private void ImprimirFactura(string detalle)
    {
        using var documento = CrearDocumento(Text, detalle);
        using var dialogo = new PrintDialog { Document = documento, UseEXDialog = true };

        try
        {
            if (dialogo.ShowDialog(this) == DialogResult.OK)
            {
                documento.Print();
            }
        }
        catch (Exception error) when (error is InvalidPrinterException or ExternalException or InvalidOperationException)
        {
            MessageBox.Show(this, $"No se pudo imprimir la factura.\n{error.Message}",
                "Imprimir factura", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private static PrintDocument CrearDocumento(string titulo, string detalle)
    {
        var documento = new PrintDocument { DocumentName = titulo, OriginAtMargins = true };
        var texto = $"{titulo}{Environment.NewLine}{Environment.NewLine}{detalle.TrimEnd()}";
        var posicion = 0;
        documento.BeginPrint += (_, _) => posicion = 0;
        documento.PrintPage += (_, pagina) =>
        {
            var graficos = pagina.Graphics ?? throw new InvalidOperationException("No se pudo preparar la página.");
            using var fuente = new Font(FontFamily.GenericSansSerif, 11);
            using var formato = StringFormat.GenericTypographic;
            var limites = new RectangleF(0, 0, pagina.MarginBounds.Width, pagina.MarginBounds.Height);
            if (limites.Width <= 0 || limites.Height <= 0)
            {
                throw new InvalidOperationException("Los márgenes no dejan espacio para imprimir la factura.");
            }

            var pendiente = texto[posicion..];
            graficos.MeasureString(pendiente, fuente, limites.Size, formato, out var caracteres, out int _);
            if (caracteres == 0)
            {
                throw new InvalidOperationException("El área de impresión es demasiado pequeña para el texto.");
            }

            graficos.DrawString(pendiente, fuente, Brushes.Black, limites, formato);
            posicion += caracteres;
            pagina.HasMorePages = posicion < texto.Length;
        };
        return documento;
    }

    private static string CrearDetalle(Factura factura)
    {
        var detalle = new StringBuilder();
        detalle.AppendLine($"Cliente: {factura.Nombre}");
        detalle.AppendLine($"Dirección: {factura.Direccion}");
        detalle.AppendLine($"Teléfono 1: {factura.Telefono1}");
        detalle.AppendLine($"Teléfono 2: {factura.Telefono2}");
        detalle.AppendLine($"N.I.F.: {factura.NIF}");
        detalle.AppendLine($"Fecha entrada: {factura.FechaEntrada:dd/MM/yyyy}");
        detalle.AppendLine($"Fecha salida: {factura.FechaSalida:dd/MM/yyyy}");
        detalle.AppendLine($"Nº Albarán: {factura.NumeroAlbaran}");
        detalle.AppendLine($"Marca: {factura.Marca}");
        detalle.AppendLine($"Modelo: {factura.Modelo}");
        detalle.AppendLine($"Síntomas observados: {factura.SintomasObservados}");
        detalle.AppendLine();
        detalle.AppendLine("Líneas:");
        foreach (var linea in factura.Lineas)
        {
            detalle.AppendLine($"- {linea.Descripcion} | Cantidad: {linea.Cantidad} | Precio: {linea.Precio:C} | Subtotal: {linea.Importe:C}");
        }
        detalle.AppendLine();
        detalle.AppendLine($"Mano de obra: {factura.ManoObra:C}");
        detalle.AppendLine($"Material: {factura.Material:C}");

        var (subtotal, iva, total) = factura.CalcularImportes();
        detalle.AppendLine($"Subtotal: {subtotal:C}");
        detalle.AppendLine($"IVA ({Factura.TasaIVA * 100:0}%): {iva:C}");
        detalle.AppendLine($"Total: {total:C}");
        detalle.AppendLine();
        detalle.AppendLine($"Notas: {factura.Notas}");
        return detalle.ToString();
    }
}
