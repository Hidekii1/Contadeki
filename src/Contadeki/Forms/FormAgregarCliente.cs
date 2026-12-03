using Contadeki.Models;

namespace Contadeki;

/// <summary>Recoge los datos para dar de alta un cliente.</summary>
public sealed class FormAgregarCliente : Form
{
    /// <summary>Obtiene el cliente creado tras confirmar el alta.</summary>
    public Cliente? Cliente
    {
        get;
        private set;
    }

    /// <summary>Inicializa el formulario de alta de clientes.</summary>
    public FormAgregarCliente()
    {
        Text = "Nuevo cliente";
        ClientSize = new Size(480, 360);
        MinimumSize = new Size(360, 280);
        var campos = Interfaz.CrearTablaCampos();
        var contenido = new Panel
        {
            Dock = DockStyle.Fill,
            AutoScroll = true,
            BackColor = Interfaz.Papel
        };
        contenido.Controls.Add(campos);
        Controls.Add(contenido);

        var nombre = AgregarCampo("Nombre");
        var telefono1 = AgregarCampo("Teléfono 1");
        var telefono2 = AgregarCampo("Teléfono 2");
        var email = AgregarCampo("Correo electrónico");
        var direccion = AgregarCampo("Dirección", new TextBox
        {
            Multiline = true,
            Height = 48
        });
        var nif = AgregarCampo("NIF");

        var aceptar = Interfaz.CrearBoton("Guardar cliente", true);
        aceptar.Click += (_, _) =>
        {
            Cliente = new Cliente
            {
                Nombre = nombre.Text,
                Telefono1 = telefono1.Text,
                Telefono2 = telefono2.Text,
                Email = email.Text,
                Direccion = direccion.Text,
                Nif = nif.Text
            };
            DialogResult = DialogResult.OK;
        };
        Interfaz.AgregarPieDialogo(this, aceptar);

        TextBox AgregarCampo(string etiqueta, TextBox? campo = null)
        {
            campo ??= new TextBox();
            Interfaz.AgregarCampo(campos, etiqueta, campo);
            return campo;
        }
    }
}
