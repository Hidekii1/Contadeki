using Contadeki.Models;

namespace Contadeki.Tests;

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

    [Fact]
    public void Impresion_ContinuaLosConceptosLargosYTerminaLaFactura()
    {
        var concepto = new LineaFactura { Descripcion = string.Concat(Enumerable.Repeat("Servicio técnico ", 720)), Cantidad = 2, Precio = 42m };
        var factura = CrearFactura(concepto);
        var filas = PlantillaFactura.Filas(factura, "Multimap").ToList();
        Assert.Equal("Multimap", filas.First().Celdas[0]);
        Assert.Equal(factura.Total.ToString("C"), filas.Single(f => f.Tipo == TipoFila.Total).Celdas[1]);
        var impresion = new ImpresionFactura(factura, "Multimap");
        using var bitmap = new Bitmap(600, 450);
        using var g = Graphics.FromImage(bitmap);
        int paginas = 1;
        while (impresion.DibujarPagina(g, bitmap.Size))
            Assert.InRange(++paginas, 2, 100);
        Assert.True(paginas > 2);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void LogoEmpresa_ImportaPngYJpegSinDependerDelArchivo(bool png)
    {
        var ruta = Path.GetTempFileName();
        byte[] datos;
        try
        {
            using var original = new Bitmap(1200, 400);
            original.Save(ruta, png ? System.Drawing.Imaging.ImageFormat.Png : System.Drawing.Imaging.ImageFormat.Jpeg);
            datos = LogoEmpresa.Importar(ruta);
        }
        finally { File.Delete(ruta); }
        using var logo = LogoEmpresa.Abrir(datos);
        Assert.Equal(new Size(900, 300), logo!.Size);
    }

    [Theory]
    [InlineData(827, 1169)]
    [InlineData(1100, 850)]
    public void Impresion_AprovechaLaHojaYConservaLaProporcionDelLogo(int ancho, int alto)
    {
        using var logo = new Bitmap(100, 50);
        using (var pincel = Graphics.FromImage(logo)) pincel.Clear(Color.Magenta);
        using var hoja = new Bitmap(ancho, alto);
        using var g = Graphics.FromImage(hoja);
        g.Clear(Color.White);
        var impresion = new ImpresionFactura(CrearFactura(), "Empresa", logo);
        Assert.False(impresion.DibujarPagina(g, hoja.Size));
        Assert.Equal(Color.Magenta.ToArgb(), hoja.GetPixel(125, 90).ToArgb());
        Assert.Equal(Color.White.ToArgb(), hoja.GetPixel(140, 90).ToArgb());
        Assert.Contains(Enumerable.Range(alto - 65, 60), y =>
            Enumerable.Range(4, ancho / 2).Any(x => hoja.GetPixel(x, y).ToArgb() != Color.White.ToArgb()));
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
