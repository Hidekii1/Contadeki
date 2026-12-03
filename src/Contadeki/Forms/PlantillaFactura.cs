using Contadeki.Models;

namespace Contadeki;

internal enum TipoFila
{
    Titulo,
    Texto,
    Destinatario,
    Columnas,
    Concepto,
    Importe,
    Total,
    Notas
}

internal sealed record FilaFactura(TipoFila Tipo, params string[] Celdas);

internal static class PlantillaFactura
{
    internal static IEnumerable<FilaFactura> GenerarFilas(Factura factura, string entorno)
    {
        yield return new(TipoFila.Titulo, string.IsNullOrWhiteSpace(factura.Emisor) ? entorno : factura.Emisor, factura.EstadoCobro);
        if (!string.IsNullOrWhiteSpace(factura.NifEmisor))
        {
            yield return new(TipoFila.Texto, $"NIF: {factura.NifEmisor}");
        }

        if (!string.IsNullOrWhiteSpace(factura.DireccionEmisor))
        {
            yield return new(TipoFila.Texto, factura.DireccionEmisor);
        }

        yield return new(TipoFila.Destinatario,
            $"FACTURAR A\n{factura.Nombre}\nNIF: {factura.Nif}\n{factura.Direccion}",
            $"FECHAS\nEntrada: {factura.FechaEntrada:dd/MM/yyyy}\nVencimiento: {factura.Vencimiento?.ToString("dd/MM/yyyy") ?? "—"}");
        yield return new(TipoFila.Columnas, "Concepto", "Uds.", "Precio", "Importe");
        foreach (var linea in factura.Lineas)
        {
            yield return new(TipoFila.Concepto, linea.Descripcion ?? "", $"{linea.Cantidad}", $"{linea.Precio:C}", $"{linea.Importe:C}");
        }

        if (factura.ManoObra != 0)
        {
            yield return new(TipoFila.Concepto, "Mano de obra", "", "", $"{factura.ManoObra:C}");
        }

        if (factura.Material != 0)
        {
            yield return new(TipoFila.Concepto, "Material", "", "", $"{factura.Material:C}");
        }

        var (baseImponible, iva, total) = factura.CalcularImportes();
        yield return new(TipoFila.Importe, "Base imponible", $"{baseImponible:C}");
        yield return new(TipoFila.Importe, $"IVA ({Factura.TasaIva:P0})", $"{iva:C}");
        yield return new(TipoFila.Total, "Total factura", $"{total:C}");
        var pie = string.Join(Environment.NewLine, new[]
        {
            string.IsNullOrWhiteSpace(factura.FormaPago) ? null : $"Forma de pago: {factura.FormaPago}",
            string.IsNullOrWhiteSpace(factura.Iban) ? null : $"IBAN: {factura.Iban}",
            factura.Notas
        }.Where(texto => !string.IsNullOrWhiteSpace(texto)));
        if (pie.Length > 0)
        {
            yield return new(TipoFila.Notas, pie);
        }
    }

    internal static Color ObtenerFondoEstado(Factura factura) => factura.Pagada == true ? Color.Honeydew : Color.OldLace;
}
