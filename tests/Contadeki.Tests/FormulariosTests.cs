using Contadeki;
using Contadeki.Data;
using Contadeki.Models;

namespace Contadeki.Tests;

[Collection("Windows Forms")]
public sealed class FormulariosTests : IDisposable
{
    private readonly string _ruta = Path.Combine(Path.GetTempPath(), $"contadeki-{Guid.NewGuid():N}.db");
    public void Dispose() => File.Delete(_ruta);

    [Fact]
    public Task MuestraClientesYFacturasVaciosEnLaPrimeraAperturaAsync() =>
        EjecutarEnStaAsync(() =>
        {
            using var formulario = new FormularioPrincipal(new BaseDatos(_ruta));
            var controles = formulario.EnumerarDescendientes().ToList();
            Assert.Empty(Assert.Single(controles.OfType<ComboBox>()).Items);
            Assert.All(controles.OfType<ListBox>(), lista => Assert.Empty(lista.Items));
            Assert.True(Assert.Single(controles.OfType<Button>(), boton => boton.Text == "Crear entorno").Enabled);
        });

    [Fact]
    public Task FiltraFacturasYLimpiaListadosAlCambiarDeEntornoAsync() =>
        EjecutarEnStaAsync(() =>
        {
            var baseDatos = new BaseDatos(_ruta);
            DatosDePrueba.Preparar(baseDatos);
            using var formulario = new FormularioPrincipal(baseDatos)
            {
                Opacity = 0,
                ShowInTaskbar = false
            };
            formulario.Show();
            var controles = formulario.EnumerarDescendientes();
            var entornos = Assert.Single(controles.OfType<ComboBox>());
            var clientes = Assert.Single(controles.OfType<ListBox>(), lista => lista.AccessibleName == "Clientes");
            var facturas = Assert.Single(controles.OfType<ListBox>(), lista => lista.AccessibleName == "Facturas");
            var detalle = Assert.Single(controles.OfType<Button>(), boton => boton.Text == "Ver detalle");

            Assert.Equal("Trabajo 1", entornos.Text);
            Assert.Equal("Juan Pérez", clientes.GetItemText(clientes.SelectedItem));
            var factura = Assert.IsType<Factura>(facturas.SelectedItem);
            var resumen = facturas.GetItemText(factura);
            Assert.StartsWith("#1 ", resumen);
            Assert.Contains(factura.Total.ToString("C"), resumen);
            Assert.True(detalle.Enabled);
            var buscar = Assert.Single(controles.OfType<TextBox>(), campo => campo.AccessibleName == "Buscar cliente o NIF");
            buscar.Text = factura.Nif;
            Assert.Single(clientes.Items.Cast<object>());
            buscar.Text = "sin coincidencias";
            Assert.Empty(clientes.Items);
            Assert.Empty(facturas.Items);
            Assert.False(detalle.Enabled);
            buscar.Clear();
            var botonesFiltro = controles.OfType<RadioButton>().ToList();
            botonesFiltro.Single(boton => boton.Text == "Pendientes").Checked = true;
            Assert.Empty(facturas.Items);
            botonesFiltro.Single(boton => boton.Text == "Pagadas").Checked = true;
            Assert.Same(factura, facturas.SelectedItem);
            botonesFiltro.Single(boton => boton.Text == "Todas").Checked = true;
            var anchoInicial = facturas.Width;
            formulario.Size = formulario.MinimumSize;
            Assert.InRange(facturas.Width, 1, anchoInicial - 1);
            var ventana = formulario.RectangleToScreen(formulario.ClientRectangle);
            Assert.All(controles.OfType<Button>(), boton =>
                Assert.True(ventana.Contains(boton.RectangleToScreen(boton.ClientRectangle)), boton.Text));

            clientes.SelectedIndex = 1;
            Assert.Empty(facturas.Items);
            Assert.False(detalle.Enabled);

            clientes.ClearSelected();
            Assert.Equal(resumen, facturas.GetItemText(Assert.Single(facturas.Items.Cast<object>())));

            entornos.SelectedIndex = 1;
            Assert.Empty(clientes.Items);
            Assert.Empty(facturas.Items);

            entornos.SelectedIndex = 0;
            entornos.SelectedIndex = -1;
            Assert.Empty(clientes.Items);
            Assert.Empty(facturas.Items);
        });

    [Fact]
    public Task MuestraLasLineasYGuardaSusImportesAlAgregarFacturaAsync() =>
        EjecutarEnStaAsync(() =>
        {
            var cliente = new Cliente
            {
                Id = 7,
                Nombre = "Cliente de prueba",
                Direccion = "Dirección de prueba",
                Telefono1 = "600000000",
                Nif = "12345678A"
            };
            using var formulario = new FormAgregarFactura(cliente)
            {
                Opacity = 0,
                ShowInTaskbar = false
            };
            formulario.Show();
            var controles = formulario.EnumerarDescendientes();
            var pestanas = Assert.Single(controles.OfType<TabControl>());
            Assert.DoesNotContain(pestanas.TabPages.Cast<TabPage>(), pagina => pagina.Text == "Emisor y pago");
            pestanas.SelectedTab = pestanas.TabPages.Cast<TabPage>().Single(pagina => pagina.Text == "Líneas e importes");
            var listado = Assert.Single(controles.OfType<ListBox>());
            var agregar = Assert.Single(controles.OfType<Button>(), boton => boton.Text == "Agregar línea");
            var aceptar = Assert.IsType<Button>(formulario.AcceptButton);
            Assert.Null(formulario.Factura);

            Assert.Single(controles.OfType<TextBox>(), control => control.AccessibleName == "Descripción de la línea").Text = "Cable HDMI";
            Assert.Single(controles.OfType<NumericUpDown>(), control => control.AccessibleName == "Cantidad").Value = 2;
            Assert.Single(controles.OfType<NumericUpDown>(), control => control.AccessibleName == "Precio unitario").Value = 10.50m;
            agregar.PerformClick();

            var elemento = Assert.Single(listado.Items.Cast<object>());
            Assert.Equal($"Cable HDMI | 2 × {10.50m:C} = {21m:C}", listado.GetItemText(elemento));
            var total = Assert.Single(controles.OfType<Label>(), etiqueta => etiqueta.Text == $"Total con IVA: {25.41m:C}");
            foreach (TabPage pagina in pestanas.TabPages)
            {
                pestanas.SelectedTab = pagina;
                Assert.True(total.Visible && aceptar.Visible);
                Assert.True(formulario.RectangleToScreen(formulario.ClientRectangle).Contains(total.RectangleToScreen(total.ClientRectangle)));
            }
            aceptar.PerformClick();

            var factura = Assert.IsType<Factura>(formulario.Factura);
            Assert.Equal(cliente.Id, factura.ClienteId);
            Assert.Equal(21m, Assert.Single(factura.Lineas).Importe);

            using var detalle = new FormDetalleFactura(factura)
            {
                Opacity = 0,
                ShowInTaskbar = false
            };
            detalle.Show();
            var contenido = Assert.Single(detalle.Controls.OfType<TextBox>());
            var imprimir = Assert.Single(detalle.Controls.OfType<Button>());
            Assert.Equal("Imprimir factura", imprimir.Text);
            Assert.True(imprimir.CanSelect);
            Assert.True(detalle.ClientRectangle.Contains(imprimir.Bounds));
            Assert.False(contenido.Bounds.IntersectsWith(imprimir.Bounds));

            var texto = contenido.Text;
            Assert.Contains($"IVA (21%): {4.41m:C}", texto);
            Assert.Contains($"Total: {25.41m:C}", texto);
        });

    [Fact]
    public Task MuestraElBotonAceptarYRecogeLosDatosAlAgregarClienteAsync() =>
        EjecutarEnStaAsync(() =>
        {
            using var formulario = new FormAgregarCliente
            {
                Opacity = 0,
                ShowInTaskbar = false
            };
            formulario.Show();
            var aceptar = Assert.IsType<Button>(formulario.AcceptButton);
            Assert.True(formulario.RectangleToScreen(formulario.ClientRectangle).Contains(aceptar.RectangleToScreen(aceptar.ClientRectangle)));
            Assert.Null(formulario.Cliente);

            var nombre = Assert.Single(formulario.EnumerarDescendientes().OfType<TextBox>(), campo => campo.AccessibleName == "Nombre");
            nombre.Text = "Cliente de prueba";
            aceptar.PerformClick();

            Assert.Equal(DialogResult.OK, formulario.DialogResult);
            Assert.Equal(nombre.Text, Assert.IsType<Cliente>(formulario.Cliente).Nombre);
        });

    private static Task EjecutarEnStaAsync(Action prueba)
    {
        var resultado = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var hilo = new Thread(() =>
        {
            try
            {
                prueba();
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
        return resultado.Task.WaitAsync(TimeSpan.FromSeconds(15));
    }
}
