using Contadeki.Models;

namespace Contadeki;

internal enum TipoFila { Titulo, Texto, Destinatario, Columnas, Concepto, Importe, Total, Notas }

internal sealed record FilaFactura(TipoFila Tipo, params string[] Celdas);

internal static class PlantillaFactura
{
    internal static IEnumerable<FilaFactura> Filas(Factura f, string entorno)
    {
        yield return new(TipoFila.Titulo, string.IsNullOrWhiteSpace(f.Emisor) ? entorno : f.Emisor, f.EstadoCobro);
        if (!string.IsNullOrWhiteSpace(f.NifEmisor)) yield return new(TipoFila.Texto, $"NIF: {f.NifEmisor}");
        if (!string.IsNullOrWhiteSpace(f.DireccionEmisor)) yield return new(TipoFila.Texto, f.DireccionEmisor);
        yield return new(TipoFila.Destinatario,
            $"FACTURAR A\n{f.Nombre}\nNIF: {f.NIF}\n{f.Direccion}",
            $"FECHAS\nEntrada: {f.FechaEntrada:dd/MM/yyyy}\nVencimiento: {f.Vencimiento?.ToString("dd/MM/yyyy") ?? "—"}");
        yield return new(TipoFila.Columnas, "Concepto", "Uds.", "Precio", "Importe");
        foreach (var linea in f.Lineas)
            yield return new(TipoFila.Concepto, linea.Descripcion ?? "", $"{linea.Cantidad}", $"{linea.Precio:C}", $"{linea.Importe:C}");
        if (f.ManoObra != 0) yield return new(TipoFila.Concepto, "Mano de obra", "", "", $"{f.ManoObra:C}");
        if (f.Material != 0) yield return new(TipoFila.Concepto, "Material", "", "", $"{f.Material:C}");

        var (baseImponible, iva, total) = f.CalcularImportes();
        yield return new(TipoFila.Importe, "Base imponible", $"{baseImponible:C}");
        yield return new(TipoFila.Importe, $"IVA ({Factura.TasaIVA:P0})", $"{iva:C}");
        yield return new(TipoFila.Total, "Total factura", $"{total:C}");
        var pie = string.Join(Environment.NewLine, new[] {
            string.IsNullOrWhiteSpace(f.FormaPago) ? null : $"Forma de pago: {f.FormaPago}",
            string.IsNullOrWhiteSpace(f.Iban) ? null : $"IBAN: {f.Iban}",
            f.Notas }.Where(s => !string.IsNullOrWhiteSpace(s)));
        if (pie.Length > 0) yield return new(TipoFila.Notas, pie);
    }

    internal static Color FondoEstado(Factura f) => f.Pagada == true ? Color.Honeydew : Color.OldLace;
}
