using Simafich2.Models;

namespace Simafich2;

/// <summary>Recoge los datos para dar de alta un cliente.</summary>
public sealed class FormAgregarCliente : Form
{
    /// <summary>Obtiene el cliente creado tras confirmar el alta.</summary>
    public Cliente? Cliente { get; private set; }

    /// <summary>Inicializa el formulario de alta de clientes.</summary>
    public FormAgregarCliente()
    {
        Text = "Agregar Cliente";
        ClientSize = new Size(280, 400);
        AutoScroll = true;

        var nombre = AgregarCampo("Nombre", 20);
        var telefono1 = AgregarCampo("Teléfono 1", 70);
        var telefono2 = AgregarCampo("Teléfono 2", 120);
        var email = AgregarCampo("Email", 170);
        var direccion = AgregarCampo("Dirección", 220, new TextBox { Multiline = true, Height = 40 });
        var nif = AgregarCampo("N.I.F.", 290);

        var aceptar = new Button { Text = "Aceptar", Top = 360, Left = 10 };
        aceptar.Click += (_, _) =>
        {
            Cliente = new Cliente
            {
                Nombre = nombre.Text,
                Telefono1 = telefono1.Text,
                Telefono2 = telefono2.Text,
                Email = email.Text,
                Direccion = direccion.Text,
                NIF = nif.Text
            };
            DialogResult = DialogResult.OK;
        };
        Controls.Add(aceptar);

        TextBox AgregarCampo(string etiqueta, int top, TextBox? campo = null)
        {
            campo ??= new TextBox();
            campo.SetBounds(10, top + 20, 250, campo.Height);
            Controls.Add(new Label { Text = etiqueta, Top = top, Left = 10, AutoSize = true });
            Controls.Add(campo);
            return campo;
        }
    }
}
