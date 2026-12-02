using Microsoft.VisualBasic;
using Microsoft.Data.Sqlite;
using Contadeki.Data;
using Contadeki.Models;

namespace Contadeki;

/// <summary>Gestiona los entornos, los clientes y las facturas de la aplicación.</summary>
public partial class Form1 : Form
{
    private readonly BaseDatos _datos;
    private Entorno? EntornoActivo => comboEntornos.SelectedItem as Entorno;
    private Cliente? ClienteSeleccionado => listBoxClientes.SelectedItem as Cliente;

    /// <summary>Abre el formulario con los datos guardados para el usuario de Windows.</summary>
    public Form1() : this(new BaseDatos(BaseDatos.RutaPredeterminada)) { }

    internal Form1(BaseDatos datos)
    {
        _datos = datos;
        InitializeComponent();

        ListControl[] listados = [comboEntornos, listBoxClientes, listBoxFacturas];
        foreach (var listado in listados)
        {
            listado.FormattingEnabled = true;
            listado.Format += FormatearElemento;
        }

        comboEntornos.SelectedIndexChanged += (_, _) =>
        {
            if (buscar.TextLength > 0) buscar.Clear();
            else ActualizarClientes();
        };
        buscar.TextChanged += (_, _) => ActualizarClientes();
        listBoxClientes.SelectedIndexChanged += AlSeleccionarCliente;
        listBoxFacturas.SelectedIndexChanged += (_, _) => ActualizarVista();
        imprimir.Click += (_, _) => Exportar(false);
        pdf.Click += (_, _) => Exportar(true);
        cobro.Click += (_, _) => EditarCobro();
        btnCrearEntorno.Click += CrearEntorno;
        btnModificarEntorno.Click += ModificarEntorno;
        btnEliminarEntorno.Click += EliminarEntorno;
        btnAgregarCliente.Click += AgregarCliente;
        btnQuitarCliente.Click += QuitarCliente;
        btnAgregarFactura.Click += AgregarFactura;
        btnVerFactura.Click += VerFactura;
        btnBorrarFactura.Click += BorrarFactura;

        if (System.ComponentModel.LicenseManager.UsageMode != System.ComponentModel.LicenseUsageMode.Designtime)
        {
            _datos.Inicializar(CrearEntornosDemo);
            comboEntornos.Items.AddRange(_datos.Cargar());
            if (comboEntornos.Items.Count > 0) comboEntornos.SelectedIndex = 0;
            if (comboEntornos.Items.Count == 0) ActualizarClientes();
        }
    }

    private static Entorno[] CrearEntornosDemo()
    {
        var juan = new Cliente
        {
            Id = 1,
            Nombre = "Juan Pérez",
            Telefono1 = "600123456",
            Telefono2 = "600000000",
            Email = "juan@correo.com",
            Direccion = "Calle Falsa 123",
            NIF = "12345678A"
        };
        var ana = new Cliente
        {
            Id = 2,
            Nombre = "Ana López",
            Telefono1 = "600654321",
            Telefono2 = "600111111",
            Email = "ana@correo.com",
            Direccion = "Avenida Real 456",
            NIF = "87654321B"
        };

        var hoy = DateTime.Today;
        var factura = new Factura
        {
            Id = 1,
            ClienteId = juan.Id,
            FechaEntrada = hoy,
            Pagada = true,
            Emisor = "Estudio Norte S.L.",
            FormaPago = "Transferencia bancaria",
            Vencimiento = hoy.AddDays(30),
            FechaSalida = hoy.AddDays(2),
            NumeroAlbaran = "A001",
            Nombre = juan.Nombre,
            Direccion = juan.Direccion,
            Telefono1 = juan.Telefono1,
            Telefono2 = juan.Telefono2,
            NIF = juan.NIF,
            Modelo = "",
            SintomasObservados = "",
            ManoObra = 50,
            Material = 30,
            Lineas =
            [
                new() { Descripcion = "Servicio de asesoramiento", Cantidad = 1, Precio = 80 },
                new() { Descripcion = "Carpeta de documentación", Cantidad = 2, Precio = 10 }
            ],
            Notas = "Entrega acordada con el cliente."
        };

        var entorno = new Entorno { Id = 1, Nombre = "Trabajo 1" };
        entorno.Clientes.AddRange([juan, ana]);
        entorno.Facturas.Add(factura);
        return [entorno, new Entorno { Id = 2, Nombre = "Trabajo 2" }];
    }

    private static void FormatearElemento(object? sender, ListControlConvertEventArgs e) =>
        e.Value = e.ListItem switch
        {
            Entorno entorno => entorno.Nombre,
            Cliente cliente => cliente.Nombre,
            Factura factura => $"#{factura.Id}    ·    {factura.FechaEntrada:dd/MM/yyyy}    ·    {factura.EstadoCobro}    ·    {factura.Total:C}",
            _ => e.Value
        };

    private void CrearEntorno(object? sender, EventArgs e)
    {
        var nombre = Interaction.InputBox("Nombre del nuevo entorno:", "Crear entorno", "Nuevo entorno");
        if (string.IsNullOrWhiteSpace(nombre))
        {
            return;
        }

        int id = 0;
        if (Guardar(() => id = _datos.CrearEntorno(nombre)))
        {
            comboEntornos.SelectedIndex = comboEntornos.Items.Add(new Entorno { Id = id, Nombre = nombre });
        }
    }

    private void ModificarEntorno(object? sender, EventArgs e)
    {
        if (EntornoActivo is not { } entorno)
        {
            return;
        }

        var nombre = Interaction.InputBox("Nuevo nombre del entorno:", "Modificar entorno", entorno.Nombre);
        if (string.IsNullOrWhiteSpace(nombre))
        {
            return;
        }

        if (!Guardar(() => _datos.RenombrarEntorno(entorno.Id, nombre))) return;
        entorno.Nombre = nombre;
        var indice = comboEntornos.SelectedIndex;
        // Volver a insertar el elemento actualiza el texto incluso si solo cambian las mayúsculas.
        comboEntornos.Items.RemoveAt(indice);
        comboEntornos.Items.Insert(indice, entorno);
        comboEntornos.SelectedIndex = indice;
    }

    private void EliminarEntorno(object? sender, EventArgs e)
    {
        if (EntornoActivo is not { } entorno ||
            !ConfirmarEliminacion($"¿Eliminar el entorno '{entorno.Nombre}' con todos sus clientes y facturas?"))
        {
            return;
        }

        if (!Guardar(() => _datos.EliminarEntorno(entorno.Id))) return;
        comboEntornos.SelectedIndex = -1;
        comboEntornos.Items.Remove(entorno);
        if (comboEntornos.Items.Count > 0)
        {
            comboEntornos.SelectedIndex = 0;
        }
    }

    private void ActualizarClientes()
    {
        listBoxClientes.SelectedIndexChanged -= AlSeleccionarCliente;
        listBoxClientes.BeginUpdate();
        try
        {
            listBoxClientes.Items.Clear();
            if (EntornoActivo is { } entorno)
            {
                foreach (var cliente in entorno.Clientes)
                {
                    var texto = buscar.Text.Trim();
                    if (cliente.Nombre.Contains(texto, StringComparison.CurrentCultureIgnoreCase) ||
                        cliente.NIF.Contains(texto, StringComparison.OrdinalIgnoreCase))
                        listBoxClientes.Items.Add(cliente);
                }

                if (listBoxClientes.Items.Count > 0)
                {
                    listBoxClientes.SelectedIndex = 0;
                }
            }
        }
        finally
        {
            listBoxClientes.EndUpdate();
            listBoxClientes.SelectedIndexChanged += AlSeleccionarCliente;
        }

        ActualizarFacturas();
    }

    private void AlSeleccionarCliente(object? sender, EventArgs e) => ActualizarFacturas();

    private void ActualizarFacturas()
    {
        listBoxFacturas.BeginUpdate();
        try
        {
            listBoxFacturas.Items.Clear();
            if (EntornoActivo is { } entorno)
            {
                var cliente = ClienteSeleccionado;
                foreach (var factura in entorno.Facturas)
                {
                    bool coincide = filtro switch
                    {
                        "Pagadas" => factura.Pagada == true,
                        "Pendientes" => factura.Pagada == false,
                        "Vencidas" => factura.EstadoCobro == "Vencida",
                        _ => true
                    };
                    if (coincide && (cliente is null ? string.IsNullOrWhiteSpace(buscar.Text) : factura.ClienteId == cliente.Id))
                    {
                        listBoxFacturas.Items.Add(factura);
                    }
                }

                if (listBoxFacturas.Items.Count > 0)
                {
                    listBoxFacturas.SelectedIndex = 0;
                }
            }
        }
        finally
        {
            listBoxFacturas.EndUpdate();
        }
        tituloClientes.Text = $"Clientes ({listBoxClientes.Items.Count})";
        tituloFacturas.Text = $"Facturas ({listBoxFacturas.Items.Count})";
        var facturas = EntornoActivo?.Facturas ?? [];
        var porCobrar = facturas.Where(f => f.Pagada == false).ToList();
        facturado.Text = $"{facturas.Sum(f => f.Total):C}";
        pendiente.Text = $"{porCobrar.Sum(f => f.Total):C}";
        activos.Text = $"{EntornoActivo?.Clientes.Count ?? 0}";
        notaFacturado.Text = facturas.Count == 1 ? "1 factura en total" : $"{facturas.Count} facturas en total";
        notaPendiente.Text = $"{porCobrar.Count} por cobrar";
        notaActivos.Text = $"{porCobrar.Count(f => f.EstadoCobro == "Vencida")} facturas vencidas";
        seleccionado.Text = ClienteSeleccionado?.Nombre ?? "";
        listBoxClientes.Invalidate();
        ActualizarVista();
    }

    private void ActualizarVista()
    {
        btnAgregarCliente.Enabled = btnModificarEntorno.Enabled = btnEliminarEntorno.Enabled = EntornoActivo is not null;
        btnQuitarCliente.Enabled = btnAgregarFactura.Enabled = ClienteSeleccionado is not null;
        var factura = listBoxFacturas.SelectedItem as Factura;
        btnVerFactura.Enabled = btnBorrarFactura.Enabled = imprimir.Enabled = pdf.Enabled = cobro.Enabled = factura is not null;
        tituloVista.Text = factura is null ? "Vista previa" : $"Vista previa · Factura #{factura.Id}";
        MostrarHoja(factura);
    }

    private void AgregarCliente(object? sender, EventArgs e)
    {
        if (EntornoActivo is not { } entorno)
        {
            MessageBox.Show(this, "Selecciona un entorno activo.");
            return;
        }

        using var formulario = new FormAgregarCliente();
        formulario.FormClosing += (_, cierre) =>
        {
            if (formulario.DialogResult == DialogResult.OK && formulario.Cliente is { } cliente)
                cierre.Cancel = !Guardar(() => cliente.Id = _datos.CrearCliente(entorno.Id, cliente));
        };
        if (formulario.ShowDialog(this) == DialogResult.OK && formulario.Cliente is { } nuevo)
        {
            entorno.Clientes.Add(nuevo);
            ActualizarClientes();
        }
    }

    private void QuitarCliente(object? sender, EventArgs e)
    {
        if (EntornoActivo is not { } entorno)
        {
            MessageBox.Show(this, "Selecciona un entorno activo.");
            return;
        }

        if (ClienteSeleccionado is not { } cliente)
        {
            MessageBox.Show(this, "Selecciona un cliente para quitar.");
            return;
        }

        if (entorno.Facturas.Exists(factura => factura.ClienteId == cliente.Id))
        {
            MessageBox.Show(this, "No se puede eliminar el cliente porque tiene facturas asociadas.");
            return;
        }

        if (ConfirmarEliminacion($"¿Seguro que desea eliminar el cliente '{cliente.Nombre}'?"))
        {
            if (!Guardar(() => _datos.EliminarCliente(entorno.Id, cliente.Id))) return;
            entorno.Clientes.Remove(cliente);
            ActualizarClientes();
        }
    }

    private void AgregarFactura(object? sender, EventArgs e)
    {
        if (EntornoActivo is not { } entorno)
        {
            MessageBox.Show(this, "Selecciona un entorno activo.");
            return;
        }

        if (ClienteSeleccionado is not { } cliente)
        {
            MessageBox.Show(this, "Selecciona un cliente para crear la factura.");
            return;
        }

        using var formulario = new FormAgregarFactura(cliente);
        formulario.FormClosing += (_, cierre) =>
        {
            if (formulario.DialogResult == DialogResult.OK && formulario.Factura is { } factura)
                cierre.Cancel = !Guardar(() => factura.Id = _datos.CrearFactura(entorno.Id, factura));
        };
        if (formulario.ShowDialog(this) == DialogResult.OK && formulario.Factura is { } nueva)
        {
            entorno.Facturas.Add(nueva);
            ActualizarFacturas();
        }
    }

    private void VerFactura(object? sender, EventArgs e)
    {
        if (EntornoActivo is not { } entorno)
        {
            MessageBox.Show(this, "Selecciona un entorno activo.");
            return;
        }

        if (listBoxFacturas.SelectedItem is not Factura factura)
        {
            MessageBox.Show(this, "Selecciona una factura para ver los detalles.");
            return;
        }

        if (!entorno.Clientes.Exists(cliente => cliente.Id == factura.ClienteId))
        {
            MessageBox.Show(this, "Cliente de la factura no encontrado.");
            return;
        }

        using var formulario = new FormDetalleFactura(factura, entorno.Nombre);
        formulario.ShowDialog(this);
    }

    private void BorrarFactura(object? sender, EventArgs e)
    {
        if (EntornoActivo is not { } entorno)
        {
            MessageBox.Show(this, "Selecciona un entorno activo.");
            return;
        }

        if (listBoxFacturas.SelectedItem is not Factura factura)
        {
            MessageBox.Show(this, "Selecciona una factura para borrar.");
            return;
        }

        if (ConfirmarEliminacion($"¿Seguro que desea borrar la factura #{factura.Id}?"))
        {
            if (!Guardar(() => _datos.EliminarFactura(entorno.Id, factura.Id))) return;
            entorno.Facturas.Remove(factura);
            ActualizarFacturas();
        }
    }

    private bool Guardar(Action cambio)
    {
        try
        {
            cambio();
            return true;
        }
        catch (Exception error) when (error is SqliteException or IOException or UnauthorizedAccessException or InvalidOperationException)
        {
            MessageBox.Show(this, $"No se pudo guardar el cambio.\n{error.Message}", "Base de datos",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
            return false;
        }
    }

    private bool ConfirmarEliminacion(string mensaje) =>
        MessageBox.Show(this, mensaje, "Confirmar eliminación", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) ==
        DialogResult.Yes;
}
