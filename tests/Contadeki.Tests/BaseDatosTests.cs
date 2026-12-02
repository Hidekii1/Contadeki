using Microsoft.Data.Sqlite;
using Contadeki;
using Contadeki.Data;
using Contadeki.Models;

namespace Contadeki.Tests;

[Collection("Windows Forms")]
public sealed class BaseDatosTests : IDisposable
{
    private readonly string _ruta = Path.Combine(Path.GetTempPath(), $"contadeki-{Guid.NewGuid():N}.db");
    public void Dispose() => File.Delete(_ruta);

    [Fact]
    public void UsaLaBaseAnteriorSiTodaviaNoExisteLaDeContadeki()
    {
        var carpeta = Directory.CreateTempSubdirectory("contadeki-");
        try
        {
            var actual = Path.Combine(carpeta.FullName, "Contadeki", "contadeki.db");
            var anterior = Path.Combine(carpeta.FullName, "Simafich", "simafich.db");
            Assert.Equal(actual, BaseDatos.ResolverRuta(carpeta.FullName));
            var datos = new BaseDatos(anterior);
            datos.Inicializar();
            datos.CrearEntorno("Mi negocio");
            var reabierta = new BaseDatos(BaseDatos.ResolverRuta(carpeta.FullName));
            Assert.Equal("Mi negocio", Assert.Single(reabierta.Cargar()).Nombre);

            new BaseDatos(actual).Inicializar();
            Assert.Equal(actual, BaseDatos.ResolverRuta(carpeta.FullName));
        }
        finally
        {
            carpeta.Delete(recursive: true);
        }
    }

    [Fact]
    public async Task ReabreElClienteYLaFacturaCreadosDesdeElFormulario()
    {
        var resultado = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var hilo = new Thread(() =>
        {
            try
            {
                var db = new BaseDatos(_ruta);
                db.Inicializar();
                db.CrearEntorno("Taller");
                using (var principal = new Form1(db) { ShowInTaskbar = false, Opacity = 0 })
                {
                    principal.Show();
                    principal.BeginInvoke(() =>
                    {
                        var alta = Application.OpenForms.OfType<FormAgregarCliente>().Single();
                        alta.Descendientes().OfType<TextBox>().Single(campo => campo.AccessibleName == "Nombre").Text = "Cliente SQLite";
                        Assert.IsType<Button>(alta.AcceptButton).PerformClick();
                    });
                    principal.Descendientes().OfType<Button>().Single(b => b.Text == "Nuevo cliente").PerformClick();
                    var clientes = principal.Descendientes().OfType<ListBox>().Single(lista => lista.SelectedItem is Cliente);
                    clientes.SelectedItem = clientes.Items.Cast<Cliente>().Single(c => c.Nombre == "Cliente SQLite");
                    principal.BeginInvoke(() =>
                    {
                        var alta = Application.OpenForms.OfType<FormAgregarFactura>().Single();
                        alta.Descendientes().OfType<NumericUpDown>().Single(n => n.AccessibleName == "Mano de obra").Value = 10m;
                        Assert.IsType<Button>(alta.AcceptButton).PerformClick();
                    });
                    principal.Descendientes().OfType<Button>().Single(b => b.Text == "Nueva factura").PerformClick();
                }
                using var reabierto = new Form1(new BaseDatos(_ruta));
                var entorno = Assert.IsType<Entorno>(reabierto.Descendientes().OfType<ComboBox>().Single().SelectedItem);
                var cliente = Assert.Single(entorno.Clientes, c => c.Nombre == "Cliente SQLite");
                Assert.Equal(12.10m, Assert.Single(entorno.Facturas, f => f.ClienteId == cliente.Id).Total);
                resultado.SetResult();
            }
            catch (Exception error) { resultado.SetException(error); }
        }) { IsBackground = true };
        hilo.SetApartmentState(ApartmentState.STA);
        hilo.Start();
        await resultado.Task.WaitAsync(TimeSpan.FromSeconds(20));
    }

    [Fact]
    public void ConservaLaFacturaCompletaAlReabrir()
    {
        var db = new BaseDatos(_ruta);
        db.Inicializar();
        int entorno = db.CrearEntorno("Taller");
        var cliente = new Cliente
        {
            Nombre = "O'Connor", Direccion = "Calle 1", Telefono1 = "0012",
            Email = "taller@example.com", NIF = "001A"
        };
        int clienteId = db.CrearCliente(entorno, cliente);
        var factura = new Factura
        {
            ClienteId = clienteId, Nombre = "Nombre al facturar", Direccion = "Dirección en la factura",
            Telefono1 = "0001", Telefono2 = "0002", NIF = "123B", NumeroAlbaran = "A-001",
            FechaEntrada = new DateTime(2026, 12, 1, 10, 15, 27), FechaSalida = new DateTime(2026, 12, 3),
            Marca = "Marca", Modelo = "TV", SintomasObservados = "Sin imagen", Notas = "Revisado\nOK",
            ManoObra = 13.15m, Material = 4.77m, Emisor = "Emisor", NifEmisor = "Identificador",
            DireccionEmisor = "Calle 2", FormaPago = "Transferencia", Iban = "Cuenta de prueba",
            Lineas = [new() { Descripcion = "Cable", Cantidad = 2, Precio = 1.37m },
                      new() { Descripcion = null, Cantidad = 1, Precio = 0.05m }]
        };
        int facturaId = db.CrearFactura(entorno, factura);
        db.RenombrarEntorno(entorno, "Taller principal");

        var reabierta = new BaseDatos(_ruta);
        reabierta.Inicializar();
        var guardado = Assert.Single(reabierta.Cargar());
        Assert.Equal((entorno, "Taller principal"), (guardado.Id, guardado.Nombre));
        var c = Assert.Single(guardado.Clientes);
        Assert.Equal((clienteId, cliente.Nombre, cliente.Direccion, cliente.Telefono1, cliente.Telefono2, cliente.Email, cliente.NIF),
                     (c.Id, c.Nombre, c.Direccion, c.Telefono1, c.Telefono2, c.Email, c.NIF));
        var f = Assert.Single(guardado.Facturas);
        Assert.Equal((facturaId, clienteId, factura.Nombre, factura.Direccion, factura.Telefono1, factura.Telefono2, factura.NIF),
                     (f.Id, f.ClienteId, f.Nombre, f.Direccion, f.Telefono1, f.Telefono2, f.NIF));
        Assert.Equal((factura.FechaEntrada, factura.FechaSalida, factura.NumeroAlbaran, factura.Marca, factura.Modelo,
                      factura.SintomasObservados, factura.Notas),
                     (f.FechaEntrada, f.FechaSalida, f.NumeroAlbaran, f.Marca, f.Modelo, f.SintomasObservados, f.Notas));
        Assert.Equal(factura.Lineas.ToArray(), f.Lineas.ToArray());
        Assert.Equal((factura.Emisor, factura.NifEmisor, factura.DireccionEmisor, factura.FormaPago, factura.Iban),
            (f.Emisor, f.NifEmisor, f.DireccionEmisor, f.FormaPago, f.Iban));
        Assert.Equal((13.15m, 4.77m, 25.0591m), (f.ManoObra, f.Material, f.Total));
    }

    [Fact]
    public void GuardaElTemaDelUsuarioYElLogoSoloEnSuEmpresa()
    {
        var db = new BaseDatos(_ruta);
        db.Inicializar();
        int taller = db.CrearEntorno("Taller");
        db.CrearEntorno("Estudio");
        Assert.Equal(SystemColorMode.System, db.LeerTema());
        byte[] logo = [1, 2, 3];
        db.GuardarConfiguracion(SystemColorMode.Dark, taller, logo);
        var reabierta = new BaseDatos(_ruta);
        Assert.Equal(SystemColorMode.Dark, reabierta.LeerTema());
        Assert.Equal(logo, reabierta.Cargar()[0].Logo);
        Assert.Null(reabierta.Cargar()[1].Logo);
        reabierta.GuardarConfiguracion(SystemColorMode.Classic, null, null);
        Assert.Equal(logo, db.Cargar()[0].Logo);
        reabierta.GuardarConfiguracion(SystemColorMode.Classic, taller, null);
        Assert.Null(db.Cargar()[0].Logo);
    }

    [Fact]
    public void ActualizaUnaBaseAnteriorYConservaElCobroAlReabrir()
    {
        var db = new BaseDatos(_ruta);
        DatosDePrueba.Preparar(db);
        var original = Assert.Single(db.Cargar()[0].Facturas);
        using (var conexion = new SqliteConnection($"Data Source={_ruta};Pooling=False"))
        {
            conexion.Open();
            using var cmd = conexion.CreateCommand();
            cmd.CommandText = """
                DROP TABLE Configuracion;
                ALTER TABLE Entornos DROP COLUMN Logo;
                DROP TABLE Cobros;
                ALTER TABLE Facturas DROP COLUMN Emisor;
                ALTER TABLE Facturas DROP COLUMN NifEmisor;
                ALTER TABLE Facturas DROP COLUMN DireccionEmisor;
                ALTER TABLE Facturas DROP COLUMN FormaPago;
                ALTER TABLE Facturas DROP COLUMN Iban;
                PRAGMA user_version=1;
                """;
            cmd.ExecuteNonQuery();
        }
        db.Inicializar();
        var entorno = db.Cargar()[0];
        var recuperada = Assert.Single(entorno.Facturas);
        Assert.Equal(original.Total, recuperada.Total);
        Assert.Equal("Sin registrar", recuperada.EstadoCobro);
        var ayer = DateTime.Today.AddDays(-1);
        db.GuardarCobro(entorno.Id, recuperada.Id, false, ayer);
        var vencida = Assert.Single(db.Cargar()[0].Facturas);
        Assert.Equal(ayer, vencida.Vencimiento);
        Assert.Equal("Vencida", vencida.EstadoCobro);
        db.GuardarCobro(entorno.Id, recuperada.Id, true, ayer);
        Assert.Equal("Pagada", Assert.Single(db.Cargar()[0].Facturas).EstadoCobro);
    }

    [Fact]
    public void AislaLosEntornosYProtegeLosClientesConFacturas()
    {
        var db = new BaseDatos(_ruta);
        DatosDePrueba.Preparar(db);
        var iniciales = db.Cargar();
        var primero = iniciales[0];
        var segundo = iniciales[1];
        var cliente = primero.Clientes[0];
        var factura = Assert.Single(primero.Facturas);
        Assert.Throws<SqliteException>(() => db.CrearFactura(segundo.Id, factura));
        Assert.Equal(cliente.Id, db.CrearCliente(segundo.Id, cliente));
        Assert.Equal(factura.Id, db.CrearFactura(segundo.Id, factura));
        Assert.Throws<SqliteException>(() => db.EliminarCliente(primero.Id, cliente.Id));
        db.EliminarEntorno(primero.Id);

        var restante = Assert.Single(db.Cargar());
        Assert.Equal(segundo.Id, restante.Id);
        Assert.Equal(factura.Lineas.ToArray(), Assert.Single(restante.Facturas).Lineas.ToArray());
        db.EliminarFactura(segundo.Id, factura.Id);
        var otroId = new BaseDatos(_ruta).CrearFactura(segundo.Id, factura);
        Assert.True(otroId > factura.Id);
        db.EliminarFactura(segundo.Id, otroId);
        db.EliminarCliente(segundo.Id, cliente.Id);
        db.EliminarEntorno(segundo.Id);
        using var reabierto = new Form1(new BaseDatos(_ruta));
        Assert.Empty(Assert.Single(reabierto.Descendientes().OfType<ComboBox>()).Items);
    }

    [Fact]
    public void UnFalloAlGuardarLasLineasRevierteTodaLaFactura()
    {
        var db = new BaseDatos(_ruta);
        DatosDePrueba.Preparar(db);
        var entorno = db.Cargar()[0];
        var factura = Assert.Single(entorno.Facturas);
        using var conexion = new SqliteConnection(new SqliteConnectionStringBuilder { DataSource = _ruta, Pooling = false }.ToString());
        conexion.Open();
        using var cmd = conexion.CreateCommand();
        cmd.CommandText = """
            CREATE TRIGGER fallo BEFORE INSERT ON LineasFactura WHEN NEW.Posicion = 1
            BEGIN SELECT RAISE(ABORT, 'Fallo simulado'); END;
            """;
        cmd.ExecuteNonQuery();
        Assert.Throws<SqliteException>(() => db.CrearFactura(entorno.Id, factura));
        Assert.Single(db.Cargar()[0].Facturas);
        cmd.CommandText = "DROP TRIGGER fallo";
        cmd.ExecuteNonQuery();
        Assert.Equal(factura.Id + 1, db.CrearFactura(entorno.Id, factura));
    }
}
