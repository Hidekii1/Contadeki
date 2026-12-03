using Contadeki.Data;
using Contadeki.Models;

namespace Contadeki.Tests;

internal static class DatosDePrueba
{
    internal static void Preparar(BaseDatos baseDatos)
    {
        baseDatos.Inicializar();
        int entorno = baseDatos.CrearEntorno("Trabajo 1");
        baseDatos.CrearEntorno("Trabajo 2");
        var cliente = new Cliente
        {
            Nombre = "Juan Pérez",
            Direccion = "Calle 1",
            Telefono1 = "600123456",
            Nif = "A1"
        };
        int id = baseDatos.CrearCliente(entorno, cliente);
        baseDatos.CrearCliente(entorno, new Cliente
        {
            Nombre = "Ana",
            Direccion = "Calle 2",
            Telefono1 = "600000000",
            Nif = "A2"
        });
        baseDatos.CrearFactura(entorno, new Factura
        {
            ClienteId = id,
            Nombre = cliente.Nombre,
            Direccion = cliente.Direccion,
            Telefono1 = cliente.Telefono1,
            Nif = cliente.Nif,
            NumeroAlbaran = "",
            Modelo = "",
            SintomasObservados = "",
            Pagada = true,
            FechaEntrada = DateTime.Today,
            FechaSalida = DateTime.Today,
            Lineas =
            [
                new()
                {
                    Descripcion = "Servicio",
                    Cantidad = 1,
                    Precio = 80
                },
                new()
                {
                    Descripcion = "Material",
                    Cantidad = 2,
                    Precio = 10
                }
            ]
        });
    }
}
