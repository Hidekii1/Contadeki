using Microsoft.VisualBasic;
using Microsoft.Data.Sqlite;
using Contadeki.Data;
using Contadeki.Models;

namespace Contadeki;

/// <summary>Gestiona los entornos, los clientes y las facturas de la aplicación.</summary>
public partial class FormularioPrincipal : Form
{
    private readonly BaseDatos _datos;
    private Entorno? EntornoActivo => _selectorEntornos.SelectedItem as Entorno;
    private Cliente? ClienteSeleccionado => _listaClientes.SelectedItem as Cliente;

    /// <summary>Abre el formulario con los datos guardados para el usuario de Windows.</summary>
    public FormularioPrincipal() : this(new BaseDatos(BaseDatos.RutaPredeterminada))
    {
    }

    internal FormularioPrincipal(BaseDatos datos, bool inicializada = false)
    {
        _datos = datos;
        InitializeComponent();

        ListControl[] listados = [_selectorEntornos, _listaClientes, _listaFacturas];
        foreach (var listado in listados)
        {
            listado.FormattingEnabled = true;
            listado.Format += FormatearElemento;
        }

        _selectorEntornos.SelectedIndexChanged += (_, _) =>
        {
            if (_busquedaClientes.TextLength > 0)
            {
                _busquedaClientes.Clear();
            }
            else
            {
                ActualizarClientes();
            }
        };
        _busquedaClientes.TextChanged += (_, _) => ActualizarClientes();
        _listaClientes.SelectedIndexChanged += ActualizarFacturasAlSeleccionarCliente;
        _listaFacturas.SelectedIndexChanged += (_, _) => ActualizarVista();
        _botonImprimir.Click += (_, _) => Exportar(false);
        _botonDescargarPdf.Click += (_, _) => Exportar(true);
        _botonEditarCobro.Click += (_, _) => EditarCobro();
        _botonCrearEntorno.Click += CrearEntorno;
        _botonModificarEntorno.Click += ModificarEntorno;
        _botonEliminarEntorno.Click += EliminarEntorno;
        _botonAgregarCliente.Click += AgregarCliente;
        _botonQuitarCliente.Click += QuitarCliente;
        _botonAgregarFactura.Click += AgregarFactura;
        _botonVerFactura.Click += VerFactura;
        _botonBorrarFactura.Click += BorrarFactura;

        if (System.ComponentModel.LicenseManager.UsageMode != System.ComponentModel.LicenseUsageMode.Designtime)
        {
            if (!inicializada)
            {
                _datos.Inicializar();
            }

            _selectorEntornos.Items.AddRange(_datos.CargarEntornos());
            if (_selectorEntornos.Items.Count > 0)
            {
                _selectorEntornos.SelectedIndex = 0;
            }

            if (_selectorEntornos.Items.Count == 0)
            {
                ActualizarClientes();
            }
        }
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
            _selectorEntornos.SelectedIndex = _selectorEntornos.Items.Add(new Entorno
            {
                Id = id,
                Nombre = nombre
            });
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

        if (!Guardar(() => _datos.RenombrarEntorno(entorno.Id, nombre)))
        {
            return;
        }

        entorno.Nombre = nombre;
        var indice = _selectorEntornos.SelectedIndex;
        // Volver a insertar el elemento actualiza el texto incluso si solo cambian las mayúsculas.
        _selectorEntornos.Items.RemoveAt(indice);
        _selectorEntornos.Items.Insert(indice, entorno);
        _selectorEntornos.SelectedIndex = indice;
    }

    private void EliminarEntorno(object? sender, EventArgs e)
    {
        if (EntornoActivo is not { } entorno ||
            !ConfirmarEliminacion($"¿Eliminar el entorno '{entorno.Nombre}' con todos sus clientes y facturas?"))
        {
            return;
        }

        if (!Guardar(() => _datos.EliminarEntorno(entorno.Id)))
        {
            return;
        }

        _selectorEntornos.SelectedIndex = -1;
        _selectorEntornos.Items.Remove(entorno);
        if (_selectorEntornos.Items.Count > 0)
        {
            _selectorEntornos.SelectedIndex = 0;
        }
    }

    private void ActualizarClientes()
    {
        _listaClientes.SelectedIndexChanged -= ActualizarFacturasAlSeleccionarCliente;
        _listaClientes.BeginUpdate();
        try
        {
            _listaClientes.Items.Clear();
            if (EntornoActivo is { } entorno)
            {
                foreach (var cliente in entorno.Clientes)
                {
                    var texto = _busquedaClientes.Text.Trim();
                    if (cliente.Nombre.Contains(texto, StringComparison.CurrentCultureIgnoreCase) ||
                        cliente.Nif.Contains(texto, StringComparison.OrdinalIgnoreCase))
                    {
                        _listaClientes.Items.Add(cliente);
                    }
                }

                if (_listaClientes.Items.Count > 0)
                {
                    _listaClientes.SelectedIndex = 0;
                }
            }
        }
        finally
        {
            _listaClientes.EndUpdate();
            _listaClientes.SelectedIndexChanged += ActualizarFacturasAlSeleccionarCliente;
        }

        ActualizarFacturas();
    }

    private void ActualizarFacturasAlSeleccionarCliente(object? sender, EventArgs e) => ActualizarFacturas();

    private void ActualizarFacturas()
    {
        _listaFacturas.BeginUpdate();
        try
        {
            _listaFacturas.Items.Clear();
            if (EntornoActivo is { } entorno)
            {
                var cliente = ClienteSeleccionado;
                foreach (var factura in entorno.Facturas)
                {
                    bool coincide = _filtro switch
                    {
                        "Pagadas" => factura.Pagada == true,
                        "Pendientes" => factura.Pagada == false,
                        "Vencidas" => factura.EstadoCobro == "Vencida",
                        _ => true
                    };
                    if (coincide && (cliente is null ? string.IsNullOrWhiteSpace(_busquedaClientes.Text) : factura.ClienteId == cliente.Id))
                    {
                        _listaFacturas.Items.Add(factura);
                    }
                }

                if (_listaFacturas.Items.Count > 0)
                {
                    _listaFacturas.SelectedIndex = 0;
                }
            }
        }
        finally
        {
            _listaFacturas.EndUpdate();
        }
        _tituloClientes.Text = $"Clientes ({_listaClientes.Items.Count})";
        _tituloFacturas.Text = $"Facturas ({_listaFacturas.Items.Count})";
        var facturas = EntornoActivo?.Facturas ?? [];
        var porCobrar = facturas.Where(factura => factura.Pagada == false).ToList();
        _facturado.Text = $"{facturas.Sum(factura => factura.Total):C}";
        _pendiente.Text = $"{porCobrar.Sum(factura => factura.Total):C}";
        _activos.Text = $"{EntornoActivo?.Clientes.Count ?? 0}";
        _notaFacturado.Text = facturas.Count == 1 ? "1 factura en total" : $"{facturas.Count} facturas en total";
        _notaPendiente.Text = $"{porCobrar.Count} por cobrar";
        _notaActivos.Text = $"{porCobrar.Count(factura => factura.EstadoCobro == "Vencida")} facturas vencidas";
        _nombreClienteSeleccionado.Text = ClienteSeleccionado?.Nombre ?? "";
        _listaClientes.Invalidate();
        ActualizarVista();
    }

    private void ActualizarVista()
    {
        _botonAgregarCliente.Enabled = _botonModificarEntorno.Enabled = _botonEliminarEntorno.Enabled = EntornoActivo is not null;
        _botonQuitarCliente.Enabled = _botonAgregarFactura.Enabled = ClienteSeleccionado is not null;
        var factura = _listaFacturas.SelectedItem as Factura;
        _botonVerFactura.Enabled = _botonBorrarFactura.Enabled = _botonImprimir.Enabled = _botonDescargarPdf.Enabled = _botonEditarCobro.Enabled = factura is not null;
        _tituloVista.Text = factura is null ? "Vista previa" : $"Vista previa · Factura #{factura.Id}";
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
            {
                cierre.Cancel = !Guardar(() => cliente.Id = _datos.CrearCliente(entorno.Id, cliente));
            }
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
            if (!Guardar(() => _datos.EliminarCliente(entorno.Id, cliente.Id)))
            {
                return;
            }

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
            {
                cierre.Cancel = !Guardar(() => factura.Id = _datos.CrearFactura(entorno.Id, factura));
            }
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

        if (_listaFacturas.SelectedItem is not Factura factura)
        {
            MessageBox.Show(this, "Selecciona una factura para ver los detalles.");
            return;
        }

        if (!entorno.Clientes.Exists(cliente => cliente.Id == factura.ClienteId))
        {
            MessageBox.Show(this, "Cliente de la factura no encontrado.");
            return;
        }

        using var formulario = new FormDetalleFactura(factura, entorno.Nombre, entorno.Logo);
        formulario.ShowDialog(this);
    }

    private void BorrarFactura(object? sender, EventArgs e)
    {
        if (EntornoActivo is not { } entorno)
        {
            MessageBox.Show(this, "Selecciona un entorno activo.");
            return;
        }

        if (_listaFacturas.SelectedItem is not Factura factura)
        {
            MessageBox.Show(this, "Selecciona una factura para borrar.");
            return;
        }

        if (ConfirmarEliminacion($"¿Seguro que desea borrar la factura #{factura.Id}?"))
        {
            if (!Guardar(() => _datos.EliminarFactura(entorno.Id, factura.Id)))
            {
                return;
            }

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
