using Simafich2.Models;
using System.Collections.Generic;
using System.Windows.Forms;

namespace Simafich2
{
    public class FormAgregarFactura : Form
    {
        public Factura Factura { get; private set; }
        private readonly List<LineaFactura> _lineas = new();
        private readonly Cliente _cliente;

        // Campos principales
        private DateTimePicker dtpEntrada = new();
        private DateTimePicker dtpSalida = new();
        private TextBox txtAlbaran = new();
        private TextBox txtNombre = new();
        private TextBox txtDireccion = new();
        private TextBox txtTelefono1 = new();
        private TextBox txtTelefono2 = new();
        private TextBox txtNIF = new();
        private TextBox txtMarca = new();
        private TextBox txtModelo = new();
        private TextBox txtSintomas = new();
        private NumericUpDown numManoObra = new();
        private NumericUpDown numMaterial = new();
        private TextBox txtNotas = new();

        // Campos para líneas
        private TextBox txtDescripcion = new();
        private NumericUpDown numCantidad = new();
        private NumericUpDown numPrecio = new();
        private Button btnAgregarLinea = new();
        private ListBox listBoxLineas = new();
        private Button btnAceptar = new();

        public FormAgregarFactura(Cliente cliente)
        {
            _cliente = cliente;
            // Se crea una factura inicial válida.
            Factura = new Factura
            {
                NumeroAlbaran = "",
                Nombre = _cliente.Nombre,
                Direccion = _cliente.Direccion,
                Telefono1 = _cliente.Telefono1,
                NIF = _cliente.NIF,
                Modelo = "",
                SintomasObservados = ""
            };

            Text = $"Nueva Factura para {_cliente.Nombre}";
            Size = new System.Drawing.Size(600, 700);

            // Controles
            int top = 20;
            Controls.Add(new Label { Text = "Fecha entrada", Top = top, Left = 10 });
            dtpEntrada.Top = top + 20; dtpEntrada.Left = 10; dtpEntrada.Width = 150;
            Controls.Add(dtpEntrada);
            Controls.Add(new Label { Text = "Fecha salida", Top = top, Left = 200 });
            dtpSalida.Top = top + 20; dtpSalida.Left = 200; dtpSalida.Width = 150;
            Controls.Add(dtpSalida);
            top += 50;
            Controls.Add(new Label { Text = "Nº Albarán", Top = top, Left = 10 });
            txtAlbaran.Top = top + 20; txtAlbaran.Left = 10; txtAlbaran.Width = 150;
            Controls.Add(txtAlbaran);
            Controls.Add(new Label { Text = "Nombre", Top = top, Left = 200 });
            txtNombre.Top = top + 20; txtNombre.Left = 200; txtNombre.Width = 150;
            Controls.Add(txtNombre);
            top += 50;
            Controls.Add(new Label { Text = "Dirección", Top = top, Left = 10 });
            txtDireccion.Top = top + 20; txtDireccion.Left = 10; txtDireccion.Width = 340; txtDireccion.Height = 40; txtDireccion.Multiline = true;
            Controls.Add(txtDireccion);
            top += 70;
            Controls.Add(new Label { Text = "Teléfono 1", Top = top, Left = 10 });
            txtTelefono1.Top = top + 20; txtTelefono1.Left = 10; txtTelefono1.Width = 150;
            Controls.Add(txtTelefono1);
            Controls.Add(new Label { Text = "Teléfono 2", Top = top, Left = 200 });
            txtTelefono2.Top = top + 20; txtTelefono2.Left = 200; txtTelefono2.Width = 150;
            Controls.Add(txtTelefono2);
            top += 50;
            Controls.Add(new Label { Text = "N.I.F.", Top = top, Left = 10 });
            txtNIF.Top = top + 20; txtNIF.Left = 10; txtNIF.Width = 150;
            Controls.Add(txtNIF);
            Controls.Add(new Label { Text = "Marca", Top = top, Left = 200 });
            txtMarca.Top = top + 20; txtMarca.Left = 200; txtMarca.Width = 150;
            Controls.Add(txtMarca);
            Controls.Add(new Label { Text = "Modelo", Top = top, Left = 400 });
            txtModelo.Top = top + 20; txtModelo.Left = 400; txtModelo.Width = 150;
            Controls.Add(txtModelo);
            top += 50;
            Controls.Add(new Label { Text = "Síntomas observados", Top = top, Left = 10 });
            txtSintomas.Top = top + 20; txtSintomas.Left = 10; txtSintomas.Width = 540; txtSintomas.Height = 40; txtSintomas.Multiline = true;
            Controls.Add(txtSintomas);
            top += 70;
            Controls.Add(new Label { Text = "Mano de obra (€)", Top = top, Left = 10 });
            numManoObra.Top = top + 20; numManoObra.Left = 10; numManoObra.Width = 100; numManoObra.DecimalPlaces = 2; numManoObra.Maximum = 10000;
            Controls.Add(numManoObra);
            Controls.Add(new Label { Text = "Material (€)", Top = top, Left = 200 });
            numMaterial.Top = top + 20; numMaterial.Left = 200; numMaterial.Width = 100; numMaterial.DecimalPlaces = 2; numMaterial.Maximum = 10000;
            Controls.Add(numMaterial);
            top += 50;
            Controls.Add(new Label { Text = "Líneas de factura", Top = top, Left = 10 });
            top += 20;
            txtDescripcion.Top = top; txtDescripcion.Left = 10; txtDescripcion.Width = 250;
            Controls.Add(txtDescripcion);
            numCantidad.Top = top; numCantidad.Left = 270; numCantidad.Width = 60; numCantidad.Minimum = 1; numCantidad.Maximum = 1000;
            Controls.Add(numCantidad);
            numPrecio.Top = top; numPrecio.Left = 340; numPrecio.Width = 80; numPrecio.DecimalPlaces = 2; numPrecio.Minimum = 0; numPrecio.Maximum = 10000;
            Controls.Add(numPrecio);
            btnAgregarLinea.Text = "Agregar línea"; btnAgregarLinea.Top = top; btnAgregarLinea.Left = 430;
            Controls.Add(btnAgregarLinea);
            top += 30;
            listBoxLineas.Top = top; listBoxLineas.Left = 10; listBoxLineas.Width = 540; listBoxLineas.Height = 80;
            Controls.Add(listBoxLineas);
            top += 90;
            Controls.Add(new Label { Text = "Notas", Top = top, Left = 10 });
            txtNotas.Top = top + 20; txtNotas.Left = 10; txtNotas.Width = 540; txtNotas.Height = 60; txtNotas.Multiline = true;
            Controls.Add(txtNotas);
            top += 90;
            btnAceptar.Text = "Aceptar"; btnAceptar.Top = top; btnAceptar.Left = 10;
            Controls.Add(btnAceptar);

            // Cargar datos del cliente
            txtNombre.Text = _cliente.Nombre;
            txtDireccion.Text = _cliente.Direccion;
            txtTelefono1.Text = _cliente.Telefono1;
            txtTelefono2.Text = _cliente.Telefono2;
            txtNIF.Text = _cliente.NIF;

            // Eventos
            btnAgregarLinea.Click += BtnAgregarLinea_Click;
            btnAceptar.Click += BtnAceptar_Click;
        }

        private void BtnAgregarLinea_Click(object? sender, System.EventArgs e)
        {
            var linea = new LineaFactura
            {
                Descripcion = txtDescripcion.Text,
                Cantidad = (int)numCantidad.Value,
                Precio = numPrecio.Value
            };
            _lineas.Add(linea);
            ActualizarLineas();
            // Limpiar campos
            txtDescripcion.Text = "";
            numCantidad.Value = 1;
            numPrecio.Value = 0;
        }

        private void BtnAceptar_Click(object? sender, System.EventArgs e)
        {
            // Actualizar el objeto Factura con los datos del formulario
            Factura.FechaEntrada = dtpEntrada.Value;
            Factura.FechaSalida = dtpSalida.Value;
            Factura.NumeroAlbaran = txtAlbaran.Text;
            Factura.Nombre = txtNombre.Text;
            Factura.Direccion = txtDireccion.Text;
            Factura.Telefono1 = txtTelefono1.Text;
            Factura.Telefono2 = txtTelefono2.Text;
            Factura.NIF = txtNIF.Text;
            Factura.Marca = txtMarca.Text;
            Factura.Modelo = txtModelo.Text;
            Factura.SintomasObservados = txtSintomas.Text;
            Factura.ManoObra = numManoObra.Value;
            Factura.Material = numMaterial.Value;
            Factura.Lineas = new List<LineaFactura>(_lineas);
            Factura.Notas = txtNotas.Text;

            DialogResult = DialogResult.OK;
            Close();
        }

        private void ActualizarLineas()
        {
            listBoxLineas.DataSource = null;
            listBoxLineas.DataSource = _lineas;
            listBoxLineas.DisplayMember = "Display"; // Usar una propiedad para mostrar
        }
    }
}
