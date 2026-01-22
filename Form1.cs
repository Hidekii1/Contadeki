using Simafich2.Models;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;

namespace Simafich2
{
    public partial class Form1 : Form
    {
        private List<Entorno> entornos = new();
        private Entorno? entornoActivo;

        public Form1()
        {
            InitializeComponent();
            InicializarEntornosDemo();
            InicializarGestionEntornos();
            ActualizarListados();
            // Actualizar facturas cuando se selecciona un cliente
            listBoxClientes.SelectedIndexChanged += (s, e) => ActualizarFacturas();
            btnAgregarCliente.Click += BtnAgregarCliente_Click;
            btnAgregarFactura.Click += BtnAgregarFactura_Click;
            btnVerFactura.Click += BtnVerFactura_Click;
            btnQuitarCliente.Click += BtnQuitarCliente_Click;
            btnBorrarFactura.Click += BtnBorrarFactura_Click;
        }

        private void InicializarEntornosDemo()
        {
            var entorno1 = new Entorno { Id = 1, Nombre = "Trabajo 1" };
            entorno1.Clientes.Add(new Cliente { Id = 1, Nombre = "Juan Pérez", Telefono1 = "600123456", Telefono2 = "600000000", Email = "juan@correo.com", Direccion = "Calle Falsa 123", NIF = "12345678A" });
            entorno1.Clientes.Add(new Cliente { Id = 2, Nombre = "Ana López", Telefono1 = "600654321", Telefono2 = "600111111", Email = "ana@correo.com", Direccion = "Avenida Real 456", NIF = "87654321B" });
            entorno1.Facturas.Add(new Factura
            {
                Id = 1,
                ClienteId = 1,
                FechaEntrada = DateTime.Today,
                FechaSalida = DateTime.Today.AddDays(2),
                NumeroAlbaran = "A001",
                Nombre = "Juan Pérez",
                Direccion = "Calle Falsa 123",
                Telefono1 = "600123456",
                Telefono2 = "600000000",
                NIF = "12345678A",
                Marca = "Samsung",
                Modelo = "QLED 55",
                SintomasObservados = "No enciende",
                ManoObra = 50,
                Material = 30,
                Lineas = new List<LineaFactura>
                {
                    new LineaFactura { Descripcion = "Reparación TV Samsung", Cantidad = 1, Precio = 80 },
                    new LineaFactura { Descripcion = "Cable HDMI", Cantidad = 2, Precio = 10 }
                },
                Notas = "Cliente solicita revisión urgente."
            });
            var entorno2 = new Entorno { Id = 2, Nombre = "Trabajo 2" };
            entornos.Add(entorno1);
            entornos.Add(entorno2);
            entornoActivo = entorno1;
        }

        private void InicializarGestionEntornos()
        {
            comboEntornos.DataSource = null;
            comboEntornos.DataSource = entornos;
            comboEntornos.DisplayMember = "Nombre";
            comboEntornos.SelectedIndexChanged += (s, e) => {
                entornoActivo = comboEntornos.SelectedItem as Entorno;
                ActualizarListados();
            };
            btnCrearEntorno.Click += (s, e) => {
                string nombre = Microsoft.VisualBasic.Interaction.InputBox("Nombre del nuevo entorno:", "Crear entorno", "Nuevo entorno");
                if (!string.IsNullOrWhiteSpace(nombre))
                {
                    var nuevo = new Entorno { Id = entornos.Count > 0 ? entornos[^1].Id + 1 : 1, Nombre = nombre };
                    entornos.Add(nuevo);
                    comboEntornos.DataSource = null;
                    comboEntornos.DataSource = entornos;
                    comboEntornos.DisplayMember = "Nombre";
                    comboEntornos.SelectedItem = nuevo;
                }
            };
            btnModificarEntorno.Click += (s, e) => {
                if (entornoActivo != null)
                {
                    string nombre = Microsoft.VisualBasic.Interaction.InputBox("Nuevo nombre del entorno:", "Modificar entorno", entornoActivo.Nombre);
                    if (!string.IsNullOrWhiteSpace(nombre))
                    {
                        entornoActivo.Nombre = nombre;
                        comboEntornos.DataSource = null;
                        comboEntornos.DataSource = entornos;
                        comboEntornos.DisplayMember = "Nombre";
                        comboEntornos.SelectedItem = entornoActivo;
                    }
                }
            };
            btnEliminarEntorno.Click += (s, e) => {
                if (entornoActivo != null)
                {
                    var confirm = MessageBox.Show($"¿Seguro que desea eliminar el entorno '{entornoActivo.Nombre}'?", "Confirmar eliminación", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
                    if (confirm == DialogResult.Yes)
                    {
                        entornos.Remove(entornoActivo);
                        comboEntornos.DataSource = null;
                        comboEntornos.DataSource = entornos;
                        comboEntornos.DisplayMember = "Nombre";
                        entornoActivo = entornos.Count > 0 ? entornos[0] : null;
                        comboEntornos.SelectedItem = entornoActivo;
                        ActualizarListados();
                    }
                }
            };
        }

        private void ActualizarListados()
        {
            if (entornoActivo == null) return;
            listBoxClientes.DataSource = null;
            listBoxClientes.DataSource = entornoActivo.Clientes;
            listBoxClientes.DisplayMember = "Nombre";

            // Mostrar facturas filtradas según el cliente seleccionado
            ActualizarFacturas();
        }

        private void ActualizarFacturas()
        {
            if (entornoActivo == null) return;
            listBoxFacturas.DataSource = null;
            if (listBoxClientes.SelectedItem is Cliente cliente)
            {
                var facturasCliente = entornoActivo.Facturas.Where(f => f.ClienteId == cliente.Id).ToList();
                listBoxFacturas.DataSource = facturasCliente;
            }
            else
            {
                listBoxFacturas.DataSource = entornoActivo.Facturas.ToList();
            }
            listBoxFacturas.DisplayMember = "Id";
        }

        private void BtnAgregarCliente_Click(object? sender, EventArgs e)
        {
            if (entornoActivo == null)
            {
                MessageBox.Show("Selecciona un entorno activo.");
                return;
            }

            var form = new FormAgregarCliente();
            if (form.ShowDialog() == DialogResult.OK)
            {
                var nuevo = form.Cliente;
                nuevo.Id = entornoActivo.Clientes.Count > 0 ? entornoActivo.Clientes[^1].Id + 1 : 1;
                entornoActivo.Clientes.Add(nuevo);
                ActualizarListados();
            }
        }

        private void BtnAgregarFactura_Click(object? sender, EventArgs e)
        {
            if (entornoActivo == null)
            {
                MessageBox.Show("Selecciona un entorno activo.");
                return;
            }

            if (listBoxClientes.SelectedItem is Cliente cliente)
            {
                var form = new FormAgregarFactura(cliente);
                if (form.ShowDialog() == DialogResult.OK)
                {
                    var nueva = form.Factura;
                    nueva.Id = entornoActivo.Facturas.Count > 0 ? entornoActivo.Facturas[^1].Id + 1 : 1;
                    nueva.ClienteId = cliente.Id;
                    entornoActivo.Facturas.Add(nueva);
                    ActualizarListados();
                }
            }
            else
            {
                MessageBox.Show("Selecciona un cliente para crear la factura.");
            }
        }

        private void BtnVerFactura_Click(object? sender, EventArgs e)
        {
            if (entornoActivo == null)
            {
                MessageBox.Show("Selecciona un entorno activo.");
                return;
            }

            if (listBoxFacturas.SelectedItem is Factura factura)
            {
                var cliente = entornoActivo.Clientes.Find(c => c.Id == factura.ClienteId);
                if (cliente == null)
                {
                    MessageBox.Show("Cliente de la factura no encontrado.");
                    return;
                }
                var form = new FormDetalleFactura(factura, cliente);
                form.ShowDialog();
            }
            else
            {
                MessageBox.Show("Selecciona una factura para ver los detalles.");
            }
        }

        private void BtnQuitarCliente_Click(object? sender, EventArgs e)
        {
            if (entornoActivo == null)
            {
                MessageBox.Show("Selecciona un entorno activo.");
                return;
            }

            if (listBoxClientes.SelectedItem is Cliente cliente)
            {
                var facturasCliente = entornoActivo.Facturas.FindAll(f => f.ClienteId == cliente.Id);
                if (facturasCliente.Count > 0)
                {
                    MessageBox.Show("No se puede eliminar el cliente porque tiene facturas asociadas.");
                    return;
                }
                var confirm = MessageBox.Show($"¿Seguro que desea eliminar el cliente '{cliente.Nombre}'?", "Confirmar eliminación", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
                if (confirm == DialogResult.Yes)
                {
                    entornoActivo.Clientes.Remove(cliente);
                    ActualizarListados();
                }
            }
            else
            {
                MessageBox.Show("Selecciona un cliente para quitar.");
            }
        }

        private void BtnBorrarFactura_Click(object? sender, EventArgs e)
        {
            if (entornoActivo == null)
            {
                MessageBox.Show("Selecciona un entorno activo.");
                return;
            }

            if (listBoxFacturas.SelectedItem is Factura factura)
            {
                var confirm = MessageBox.Show($"¿Seguro que desea borrar la factura #{factura.Id}?", "Confirmar eliminación", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
                if (confirm == DialogResult.Yes)
                {
                    entornoActivo.Facturas.Remove(factura);
                    ActualizarListados();
                }
            }
            else
            {
                MessageBox.Show("Selecciona una factura para borrar.");
            }
        }
    }
}
