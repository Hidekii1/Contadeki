using Simafich2;
using Simafich2.Data;
using Simafich2.Models;

namespace Simafich.Tests;

[Collection("Windows Forms")]
public sealed class FormulariosTests : IDisposable
{
    private readonly string _ruta = Path.Combine(Path.GetTempPath(), $"simafich-{Guid.NewGuid():N}.db");
    public void Dispose() => File.Delete(_ruta);

    [Fact]
    public Task FormularioPrincipal_FiltraFacturasYLimpiaListadosAlCambiarDeEntornoAsync() =>
        EjecutarEnStaAsync(() =>
        {
            using var formulario = new Form1(new BaseDatos(_ruta)) { Opacity = 0, ShowInTaskbar = false };
            formulario.Show();
            var entornos = Assert.Single(formulario.Controls.OfType<ComboBox>());
            var clientes = formulario.Controls.OfType<ListBox>().First();
            var facturas = formulario.Controls.OfType<ListBox>().Last();

            Assert.Equal("Trabajo 1", entornos.Text);
            Assert.Equal("Juan Pérez", clientes.GetItemText(clientes.SelectedItem));
            Assert.Equal("1", facturas.GetItemText(facturas.SelectedItem));

            clientes.SelectedIndex = 1;
            Assert.Empty(facturas.Items);

            clientes.ClearSelected();
            Assert.Equal("1", facturas.GetItemText(Assert.Single(facturas.Items.Cast<object>())));

            entornos.SelectedIndex = 1;
            Assert.Empty(clientes.Items);
            Assert.Empty(facturas.Items);

            entornos.SelectedIndex = 0;
            entornos.SelectedIndex = -1;
            Assert.Empty(clientes.Items);
            Assert.Empty(facturas.Items);
        });

    [Fact]
    public Task AgregarFactura_MuestraLasLineasYGuardaSusImportesAsync() =>
        EjecutarEnStaAsync(() =>
        {
            var cliente = new Cliente
            {
                Id = 7,
                Nombre = "Cliente de prueba",
                Direccion = "Dirección de prueba",
                Telefono1 = "600000000",
                NIF = "12345678A"
            };
            using var formulario = new FormAgregarFactura(cliente) { Opacity = 0, ShowInTaskbar = false };
            formulario.Show();
            var controles = formulario.Controls.Cast<Control>();
            var listado = Assert.Single(controles.OfType<ListBox>());
            var agregar = Assert.Single(controles.OfType<Button>(), boton => boton.Text == "Agregar línea");
            var aceptar = Assert.Single(controles.OfType<Button>(), boton => boton.Text == "Aceptar");
            Assert.Null(formulario.Factura);

            Assert.Single(controles.OfType<TextBox>(), control => control.AccessibleName == "Descripción de la línea").Text = "Cable HDMI";
            Assert.Single(controles.OfType<NumericUpDown>(), control => control.AccessibleName == "Cantidad").Value = 2;
            Assert.Single(controles.OfType<NumericUpDown>(), control => control.AccessibleName == "Precio unitario").Value = 10.50m;
            agregar.PerformClick();

            var elemento = Assert.Single(listado.Items.Cast<object>());
            Assert.Equal($"Cable HDMI | 2 × {10.50m:C} = {21m:C}", listado.GetItemText(elemento));
            aceptar.PerformClick();

            var factura = Assert.IsType<Factura>(formulario.Factura);
            Assert.Equal(cliente.Id, factura.ClienteId);
            Assert.Equal(21m, Assert.Single(factura.Lineas).Importe);

            using var detalle = new FormDetalleFactura(factura) { Opacity = 0, ShowInTaskbar = false };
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
    public Task AgregarCliente_MuestraElBotonAceptarYRecogeLosDatosAsync() =>
        EjecutarEnStaAsync(() =>
        {
            using var formulario = new FormAgregarCliente { Opacity = 0, ShowInTaskbar = false };
            formulario.Show();
            var aceptar = Assert.Single(formulario.Controls.OfType<Button>());
            Assert.True(formulario.ClientRectangle.Contains(aceptar.Bounds));
            Assert.Null(formulario.Cliente);

            var nombre = formulario.Controls.OfType<TextBox>().First();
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
        }) { IsBackground = true };
        hilo.SetApartmentState(ApartmentState.STA);
        hilo.Start();
        return resultado.Task.WaitAsync(TimeSpan.FromSeconds(15));
    }
}
