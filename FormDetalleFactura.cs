using Simafich2.Models;
using System.Windows.Forms;
using System.Text;

namespace Simafich2
{
    public class FormDetalleFactura : Form
    {
        public FormDetalleFactura(Factura factura, Cliente cliente)
        {
            Text = $"Factura #{factura.Id}";
            Size = new System.Drawing.Size(400, 500);
            var sb = new StringBuilder();
            sb.AppendLine($"Cliente: {factura.Nombre}");
            sb.AppendLine($"Dirección: {factura.Direccion}");
            sb.AppendLine($"Teléfono 1: {factura.Telefono1}");
            sb.AppendLine($"Teléfono 2: {factura.Telefono2}");
            sb.AppendLine($"N.I.F.: {factura.NIF}");
            sb.AppendLine($"Fecha entrada: {factura.FechaEntrada:dd/MM/yyyy}");
            sb.AppendLine($"Fecha salida: {factura.FechaSalida:dd/MM/yyyy}");
            sb.AppendLine($"Nº Albarán: {factura.NumeroAlbaran}");
            sb.AppendLine($"Marca: {factura.Marca}");
            sb.AppendLine($"Modelo: {factura.Modelo}");
            sb.AppendLine($"Síntomas observados: {factura.SintomasObservados}");
            sb.AppendLine("\nLíneas:");
            foreach (var linea in factura.Lineas)
            {
                sb.AppendLine($"- {linea.Descripcion} | Cantidad: {linea.Cantidad} | Precio: {linea.Precio:C} | Subtotal: {(linea.Precio * linea.Cantidad):C}");
            }
            sb.AppendLine($"\nMano de obra: {factura.ManoObra:C}");
            sb.AppendLine($"Material: {factura.Material:C}");
            sb.AppendLine($"Subtotal: {factura.Subtotal:C}");
            sb.AppendLine($"IVA (21%): {factura.IVA:C}");
            sb.AppendLine($"Total: {factura.Total:C}");
            sb.AppendLine($"\nNotas: {factura.Notas}");
            var txtDetalle = new TextBox {
                Multiline = true,
                ReadOnly = true,
                ScrollBars = ScrollBars.Vertical,
                Dock = DockStyle.Fill,
                Text = sb.ToString()
            };
            Controls.Add(txtDetalle);
        }
    }
}
