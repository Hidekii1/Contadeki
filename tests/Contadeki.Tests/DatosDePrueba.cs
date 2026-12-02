using Contadeki.Data;
using Contadeki.Models;

namespace Contadeki.Tests;

internal static class DatosDePrueba
{
    internal static void Preparar(BaseDatos db)
    {
        db.Inicializar();
        int entorno = db.CrearEntorno("Trabajo 1");
        db.CrearEntorno("Trabajo 2");
        var cliente = new Cliente { Nombre = "Juan Pérez", Direccion = "Calle 1", Telefono1 = "600123456", NIF = "A1" };
        int id = db.CrearCliente(entorno, cliente);
        db.CrearCliente(entorno, new Cliente { Nombre = "Ana", Direccion = "Calle 2", Telefono1 = "600000000", NIF = "A2" });
        db.CrearFactura(entorno, new Factura
        {
            ClienteId = id, Nombre = cliente.Nombre, Direccion = cliente.Direccion, Telefono1 = cliente.Telefono1,
            NIF = cliente.NIF, NumeroAlbaran = "", Modelo = "", SintomasObservados = "", Pagada = true,
            FechaEntrada = DateTime.Today, FechaSalida = DateTime.Today,
            Lineas = [new() { Descripcion = "Servicio", Cantidad = 1, Precio = 80 },
                new() { Descripcion = "Material", Cantidad = 2, Precio = 10 }]
        });
    }
}
