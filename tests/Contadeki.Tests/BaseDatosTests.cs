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
    public void UsaLaCarpetaLocalDeContadeki()
    {
        var local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        Assert.Equal(Path.Combine(local, "Contadeki", "contadeki.db"), BaseDatos.RutaPredeterminada);
    }

    [Fact]
    public async Task ReabreElClienteYLaFacturaCreadosDesdeElFormulario()
    {
        var resultado = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var hilo = new Thread(() =>
        {
            try
            {
                var baseDatos = new BaseDatos(_ruta);
                baseDatos.Inicializar();
                baseDatos.CrearEntorno("Taller");
                using (var principal = new FormularioPrincipal(baseDatos)
                {
                    ShowInTaskbar = false,
                    Opacity = 0
                })
                {
                    principal.Show();
                    principal.BeginInvoke(() =>
                    {
                        var alta = Application.OpenForms.OfType<FormAgregarCliente>().Single();
                        alta.EnumerarDescendientes().OfType<TextBox>().Single(campo => campo.AccessibleName == "Nombre").Text = "Cliente SQLite";
                        Assert.IsType<Button>(alta.AcceptButton).PerformClick();
                    });
                    principal.EnumerarDescendientes().OfType<Button>().Single(boton => boton.Text == "Nuevo cliente").PerformClick();
                    var clientes = principal.EnumerarDescendientes().OfType<ListBox>().Single(lista => lista.SelectedItem is Cliente);
                    clientes.SelectedItem = clientes.Items.Cast<Cliente>().Single(candidato => candidato.Nombre == "Cliente SQLite");
                    principal.BeginInvoke(() =>
                    {
                        var alta = Application.OpenForms.OfType<FormAgregarFactura>().Single();
                        alta.EnumerarDescendientes().OfType<NumericUpDown>().Single(campo => campo.AccessibleName == "Mano de obra").Value = 10m;
                        Assert.IsType<Button>(alta.AcceptButton).PerformClick();
                    });
                    principal.EnumerarDescendientes().OfType<Button>().Single(boton => boton.Text == "Nueva factura").PerformClick();
                }
                using var reabierto = new FormularioPrincipal(new BaseDatos(_ruta));
                var entorno = Assert.IsType<Entorno>(reabierto.EnumerarDescendientes().OfType<ComboBox>().Single().SelectedItem);
                var cliente = Assert.Single(entorno.Clientes, candidato => candidato.Nombre == "Cliente SQLite");
                Assert.Equal(12.10m, Assert.Single(entorno.Facturas, factura => factura.ClienteId == cliente.Id).Total);
                resultado.SetResult();
            }
            catch (Exception error)
            {
                resultado.SetException(error);
            }
        })
        {
            IsBackground = true
        };
        hilo.SetApartmentState(ApartmentState.STA);
        hilo.Start();
        await resultado.Task.WaitAsync(TimeSpan.FromSeconds(20));
    }

    [Fact]
    public void ConservaLaFacturaCompletaAlReabrir()
    {
        var baseDatos = new BaseDatos(_ruta);
        baseDatos.Inicializar();
        int entorno = baseDatos.CrearEntorno("Taller");
        var cliente = new Cliente
        {
            Nombre = "O'Connor",
            Direccion = "Calle 1",
            Telefono1 = "0012",
            Email = "taller@example.com",
            Nif = "001A"
        };
        int clienteId = baseDatos.CrearCliente(entorno, cliente);
        var factura = new Factura
        {
            ClienteId = clienteId,
            Nombre = "Nombre al facturar",
            Direccion = "Dirección en la factura",
            Telefono1 = "0001",
            Telefono2 = "0002",
            Nif = "123B",
            NumeroAlbaran = "A-001",
            FechaEntrada = new DateTime(2026, 12, 1, 10, 15, 27),
            FechaSalida = new DateTime(2026, 12, 3),
            Marca = "Marca",
            Modelo = "TV",
            SintomasObservados = "Sin imagen",
            Notas = "Revisado\nOK",
            ManoObra = 13.15m,
            Material = 4.77m,
            Emisor = "Emisor",
            NifEmisor = "Identificador",
            DireccionEmisor = "Calle 2",
            FormaPago = "Transferencia",
            Iban = "Cuenta de prueba",
            Lineas =
            [
                new()
                {
                    Descripcion = "Cable",
                    Cantidad = 2,
                    Precio = 1.37m
                },
                new()
                {
                    Descripcion = null,
                    Cantidad = 1,
                    Precio = 0.05m
                }
            ]
        };
        int facturaId = baseDatos.CrearFactura(entorno, factura);
        baseDatos.RenombrarEntorno(entorno, "Taller principal");

        var reabierta = new BaseDatos(_ruta);
        reabierta.Inicializar();
        var guardado = Assert.Single(reabierta.CargarEntornos());
        Assert.Equal((entorno, "Taller principal"), (guardado.Id, guardado.Nombre));
        var clienteGuardado = Assert.Single(guardado.Clientes);
        Assert.Equal((clienteId, cliente.Nombre, cliente.Direccion, cliente.Telefono1, cliente.Telefono2, cliente.Email, cliente.Nif),
                     (clienteGuardado.Id, clienteGuardado.Nombre, clienteGuardado.Direccion, clienteGuardado.Telefono1, clienteGuardado.Telefono2, clienteGuardado.Email, clienteGuardado.Nif));
        var facturaGuardada = Assert.Single(guardado.Facturas);
        Assert.Equal((facturaId, clienteId, factura.Nombre, factura.Direccion, factura.Telefono1, factura.Telefono2, factura.Nif),
                     (facturaGuardada.Id, facturaGuardada.ClienteId, facturaGuardada.Nombre, facturaGuardada.Direccion, facturaGuardada.Telefono1, facturaGuardada.Telefono2, facturaGuardada.Nif));
        Assert.Equal((factura.FechaEntrada, factura.FechaSalida, factura.NumeroAlbaran, factura.Marca, factura.Modelo,
                      factura.SintomasObservados, factura.Notas),
                     (facturaGuardada.FechaEntrada, facturaGuardada.FechaSalida, facturaGuardada.NumeroAlbaran, facturaGuardada.Marca, facturaGuardada.Modelo, facturaGuardada.SintomasObservados, facturaGuardada.Notas));
        Assert.Equal(factura.Lineas.ToArray(), facturaGuardada.Lineas.ToArray());
        Assert.Equal((factura.Emisor, factura.NifEmisor, factura.DireccionEmisor, factura.FormaPago, factura.Iban),
            (facturaGuardada.Emisor, facturaGuardada.NifEmisor, facturaGuardada.DireccionEmisor, facturaGuardada.FormaPago, facturaGuardada.Iban));
        Assert.Equal((13.15m, 4.77m, 25.0591m), (facturaGuardada.ManoObra, facturaGuardada.Material, facturaGuardada.Total));
    }

    [Fact]
    public void GuardaElTemaDelUsuarioYElLogoSoloEnSuEmpresa()
    {
        var baseDatos = new BaseDatos(_ruta);
        baseDatos.Inicializar();
        int taller = baseDatos.CrearEntorno("Taller");
        baseDatos.CrearEntorno("Estudio");
        Assert.Equal(SystemColorMode.System, baseDatos.LeerTema());
        byte[] logo = [1, 2, 3];
        baseDatos.GuardarConfiguracion(SystemColorMode.Dark, taller, logo);
        var reabierta = new BaseDatos(_ruta);
        Assert.Equal(SystemColorMode.Dark, reabierta.LeerTema());
        Assert.Equal(logo, reabierta.CargarEntornos()[0].Logo);
        Assert.Null(reabierta.CargarEntornos()[1].Logo);
        reabierta.GuardarConfiguracion(SystemColorMode.Classic, null, null);
        Assert.Equal(logo, baseDatos.CargarEntornos()[0].Logo);
        reabierta.GuardarConfiguracion(SystemColorMode.Classic, taller, null);
        Assert.Null(baseDatos.CargarEntornos()[0].Logo);
    }

    [Fact]
    public void ActualizaUnaBaseAnteriorYConservaElCobroAlReabrir()
    {
        var baseDatos = new BaseDatos(_ruta);
        DatosDePrueba.Preparar(baseDatos);
        var original = Assert.Single(baseDatos.CargarEntornos()[0].Facturas);
        using (var conexion = new SqliteConnection($"Data Source={_ruta};Pooling=False"))
        {
            conexion.Open();
            using var comando = conexion.CreateCommand();
            comando.CommandText = """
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
            comando.ExecuteNonQuery();
        }
        baseDatos.Inicializar();
        var entorno = baseDatos.CargarEntornos()[0];
        var recuperada = Assert.Single(entorno.Facturas);
        Assert.Equal(original.Total, recuperada.Total);
        Assert.Equal("Sin registrar", recuperada.EstadoCobro);
        var ayer = DateTime.Today.AddDays(-1);
        baseDatos.GuardarCobro(entorno.Id, recuperada.Id, false, ayer);
        var vencida = Assert.Single(baseDatos.CargarEntornos()[0].Facturas);
        Assert.Equal(ayer, vencida.Vencimiento);
        Assert.Equal("Vencida", vencida.EstadoCobro);
        baseDatos.GuardarCobro(entorno.Id, recuperada.Id, true, ayer);
        Assert.Equal("Pagada", Assert.Single(baseDatos.CargarEntornos()[0].Facturas).EstadoCobro);
    }

    [Fact]
    public void AislaLosEntornosYProtegeLosClientesConFacturas()
    {
        var baseDatos = new BaseDatos(_ruta);
        DatosDePrueba.Preparar(baseDatos);
        var iniciales = baseDatos.CargarEntornos();
        var primero = iniciales[0];
        var segundo = iniciales[1];
        var cliente = primero.Clientes[0];
        var factura = Assert.Single(primero.Facturas);
        Assert.Throws<SqliteException>(() => baseDatos.CrearFactura(segundo.Id, factura));
        Assert.Equal(cliente.Id, baseDatos.CrearCliente(segundo.Id, cliente));
        Assert.Equal(factura.Id, baseDatos.CrearFactura(segundo.Id, factura));
        Assert.Throws<SqliteException>(() => baseDatos.EliminarCliente(primero.Id, cliente.Id));
        baseDatos.EliminarEntorno(primero.Id);

        var restante = Assert.Single(baseDatos.CargarEntornos());
        Assert.Equal(segundo.Id, restante.Id);
        Assert.Equal(factura.Lineas.ToArray(), Assert.Single(restante.Facturas).Lineas.ToArray());
        baseDatos.EliminarFactura(segundo.Id, factura.Id);
        var otroId = new BaseDatos(_ruta).CrearFactura(segundo.Id, factura);
        Assert.True(otroId > factura.Id);
        baseDatos.EliminarFactura(segundo.Id, otroId);
        baseDatos.EliminarCliente(segundo.Id, cliente.Id);
        baseDatos.EliminarEntorno(segundo.Id);
        using var reabierto = new FormularioPrincipal(new BaseDatos(_ruta));
        Assert.Empty(Assert.Single(reabierto.EnumerarDescendientes().OfType<ComboBox>()).Items);
    }

    [Fact]
    public void RevierteTodaLaFacturaSiFallaAlGuardarLasLineas()
    {
        var baseDatos = new BaseDatos(_ruta);
        DatosDePrueba.Preparar(baseDatos);
        var entorno = baseDatos.CargarEntornos()[0];
        var factura = Assert.Single(entorno.Facturas);
        using var conexion = new SqliteConnection(new SqliteConnectionStringBuilder
        {
            DataSource = _ruta,
            Pooling = false
        }.ToString());
        conexion.Open();
        using var comando = conexion.CreateCommand();
        comando.CommandText = """
            CREATE TRIGGER fallo BEFORE INSERT ON LineasFactura WHEN NEW.Posicion = 1
            BEGIN SELECT RAISE(ABORT, 'Fallo simulado'); END;
            """;
        comando.ExecuteNonQuery();
        Assert.Throws<SqliteException>(() => baseDatos.CrearFactura(entorno.Id, factura));
        Assert.Single(baseDatos.CargarEntornos()[0].Facturas);
        comando.CommandText = "DROP TRIGGER fallo";
        comando.ExecuteNonQuery();
        Assert.Equal(factura.Id + 1, baseDatos.CrearFactura(entorno.Id, factura));
    }
}
