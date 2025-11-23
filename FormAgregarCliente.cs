using Simafich2.Models;
using System.Windows.Forms;

namespace Simafich2
{
    public class FormAgregarCliente : Form
    {
        public Cliente Cliente { get; private set; } = new Cliente
        {
            Nombre = string.Empty,
            Telefono1 = string.Empty,
            Direccion = string.Empty,
            NIF = string.Empty
        };
        private TextBox txtNombre = new();
        private TextBox txtTelefono = new();
        private TextBox txtTelefono2 = new();
        private TextBox txtEmail = new();
        private TextBox txtDireccion = new();
        private TextBox txtNIF = new();
        private Button btnAceptar = new();

        public FormAgregarCliente()
        {
            Text = "Agregar Cliente";
            Size = new System.Drawing.Size(300, 300);
            var lblNombre = new Label { Text = "Nombre", Top = 20, Left = 10 };
            txtNombre.Top = 40; txtNombre.Left = 10; txtNombre.Width = 250;
            var lblTelefono1 = new Label { Text = "Teléfono 1", Top = 70, Left = 10 };
            txtTelefono.Top = 90; txtTelefono.Left = 10; txtTelefono.Width = 250;
            var lblTelefono2 = new Label { Text = "Teléfono 2", Top = 120, Left = 10 };
            txtTelefono2.Top = 140; txtTelefono2.Left = 10; txtTelefono2.Width = 250;
            var lblEmail = new Label { Text = "Email", Top = 170, Left = 10 };
            txtEmail.Top = 190; txtEmail.Left = 10; txtEmail.Width = 250;
            var lblDireccion = new Label { Text = "Dirección", Top = 220, Left = 10 };
            txtDireccion.Top = 240; txtDireccion.Left = 10; txtDireccion.Width = 250; txtDireccion.Height = 40; txtDireccion.Multiline = true;
            var lblNIF = new Label { Text = "N.I.F.", Top = 290, Left = 10 };
            txtNIF.Top = 310; txtNIF.Left = 10; txtNIF.Width = 250;
            btnAceptar.Text = "Aceptar"; btnAceptar.Top = 360; btnAceptar.Left = 10;
            btnAceptar.Click += (s, e) => {
                Cliente.Nombre = txtNombre.Text;
                Cliente.Telefono1 = txtTelefono.Text;
                Cliente.Telefono2 = txtTelefono2.Text;
                Cliente.Email = txtEmail.Text;
                Cliente.Direccion = txtDireccion.Text;
                Cliente.NIF = txtNIF.Text;
                DialogResult = DialogResult.OK;
                Close();
            };
            Controls.AddRange(new Control[] { lblNombre, txtNombre, lblTelefono1, txtTelefono, lblTelefono2, txtTelefono2, lblEmail, txtEmail, lblDireccion, txtDireccion, lblNIF, txtNIF, btnAceptar });
        }
    }
}
