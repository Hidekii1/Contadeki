using Simafich2.Models;

namespace Simafich.Tests;

public sealed class FacturaTests
{
    [Fact]
    public void CalcularImportes_ConservaElIvaDecimalSinRedondear()
    {
        var factura = CrearFactura(
            new LineaFactura { Cantidad = 2, Precio = 0.05m },
            new LineaFactura { Cantidad = 3, Precio = 0.10m });

        var importes = factura.CalcularImportes();

        Assert.Equal((10.63m, 2.2323m, 12.8623m), importes);
        Assert.Equal(importes, (factura.Subtotal, factura.IVA, factura.Total));
    }

    [Fact]
    public void CalcularImportes_IncluyeManoDeObraYMaterialSinLineas()
    {
        var factura = CrearFactura();

        var importes = factura.CalcularImportes();

        Assert.Equal((10.23m, 2.1483m, 12.3783m), importes);
    }

    private static Factura CrearFactura(params LineaFactura[] lineas) =>
        new()
        {
            NumeroAlbaran = "A001",
            Nombre = "Cliente de prueba",
            Direccion = "Dirección de prueba",
            Telefono1 = "600000000",
            NIF = "12345678A",
            Modelo = "Modelo de prueba",
            SintomasObservados = "Sin imagen",
            ManoObra = 10m,
            Material = 0.23m,
            Lineas = lineas
        };
}
