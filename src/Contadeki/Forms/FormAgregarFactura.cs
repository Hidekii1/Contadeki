using Contadeki.Models;

namespace Contadeki;

/// <summary>Recoge los datos y los conceptos de una factura para un cliente.</summary>
public sealed class FormAgregarFactura : Form
{
    private readonly int _clienteId;
    private readonly DateTimePicker _entrada = new();
    private readonly DateTimePicker _salida = new();
    private readonly TextBox _albaran = new();
    private readonly TextBox _nombre = new();
    private readonly TextBox _direccion = new()
    {
        Multiline = true,
        Height = 40
    };
    private readonly TextBox _telefono1 = new();
    private readonly TextBox _telefono2 = new();
    private readonly TextBox _nif = new();
    private readonly TextBox _marca = new();
    private readonly TextBox _modelo = new();
    private readonly TextBox _sintomas = new()
    {
        Multiline = true,
        Height = 40
    };
    private readonly NumericUpDown _manoObra = new()
    {
        DecimalPlaces = 2,
        Maximum = 10000,
        AccessibleName = "Mano de obra"
    };
    private readonly NumericUpDown _material = new()
    {
        DecimalPlaces = 2,
        Maximum = 10000,
        AccessibleName = "Material"
    };
    private readonly TextBox _notas = new()
    {
        Multiline = true,
        Height = 60
    };
    private readonly TextBox _descripcion = new()
    {
        AccessibleName = "Descripción de la línea"
    };
    private readonly NumericUpDown _cantidad = new()
    {
        Minimum = 1,
        Maximum = 1000,
        AccessibleName = "Cantidad"
    };
    private readonly NumericUpDown _precio = new()
    {
        DecimalPlaces = 2,
        Maximum = 10000,
        AccessibleName = "Precio unitario"
    };
    private readonly ListBox _listadoLineas = new()
    {
        FormattingEnabled = true
    };
    private readonly Label _total = new()
    {
        AutoSize = true,
        Anchor = AnchorStyles.Left,
        ForeColor = Interfaz.Tinta
    };

    /// <summary>Obtiene la factura creada tras confirmar el alta.</summary>
    public Factura? Factura
    {
        get;
        private set;
    }

    /// <summary>Inicializa el formulario con los datos del cliente seleccionado.</summary>
    /// <param name="cliente">El cliente al que se asociará la factura.</param>
    public FormAgregarFactura(Cliente cliente)
    {
        _clienteId = cliente.Id;
        Text = $"Nueva factura · {cliente.Nombre}";
        ClientSize = new Size(600, 450);
        MinimumSize = new Size(420, 320);
        var pestanas = new TabControl
        {
            Dock = DockStyle.Fill
        };
        Controls.Add(pestanas);

        var datos = CrearPagina(pestanas, "Cliente y fechas");
        _entrada.Format = _salida.Format = DateTimePickerFormat.Short;
        Interfaz.AgregarCampo(datos, "Fecha de entrada", _entrada);
        Interfaz.AgregarCampo(datos, "Fecha de salida", _salida);
        Interfaz.AgregarCampo(datos, "Nº de albarán", _albaran);
        Interfaz.AgregarCampo(datos, "Nombre", _nombre);
        Interfaz.AgregarCampo(datos, "Dirección", _direccion);
        Interfaz.AgregarCampo(datos, "Teléfono 1", _telefono1);
        Interfaz.AgregarCampo(datos, "Teléfono 2", _telefono2);
        Interfaz.AgregarCampo(datos, "NIF", _nif);

        var conceptos = CrearPagina(pestanas, "Líneas e importes");
        Interfaz.AgregarCampo(conceptos, "Descripción", _descripcion);
        Interfaz.AgregarCampo(conceptos, "Cantidad", _cantidad);
        Interfaz.AgregarCampo(conceptos, "Precio unitario (€)", _precio);
        var agregarLinea = Interfaz.CrearBoton("Agregar línea");
        agregarLinea.Click += AgregarLinea;
        conceptos.Controls.Add(agregarLinea, 1, conceptos.RowCount++);
        _listadoLineas.Height = 80;
        _listadoLineas.HorizontalScrollbar = true;
        _listadoLineas.Format += FormatearLinea;
        Interfaz.AgregarCampo(conceptos, "Líneas de factura", _listadoLineas);
        Interfaz.AgregarCampo(conceptos, "Mano de obra (€)", _manoObra);
        Interfaz.AgregarCampo(conceptos, "Material (€)", _material);

        var detalles = CrearPagina(pestanas, "Detalles opcionales");
        Interfaz.AgregarCampo(detalles, "Notas", _notas);
        Interfaz.AgregarCampo(detalles, "Observaciones", _sintomas);
        Interfaz.AgregarCampo(detalles, "Marca", _marca);
        Interfaz.AgregarCampo(detalles, "Modelo", _modelo);
        var aceptar = Interfaz.CrearBoton("Guardar factura", true);
        aceptar.Click += ConfirmarFactura;
        Interfaz.AgregarPieDialogo(this, aceptar, _total);
        _manoObra.ValueChanged += (_, _) => ActualizarTotal();
        _material.ValueChanged += (_, _) => ActualizarTotal();

        _nombre.Text = cliente.Nombre;
        _direccion.Text = cliente.Direccion;
        _telefono1.Text = cliente.Telefono1;
        _telefono2.Text = cliente.Telefono2;
        _nif.Text = cliente.Nif;
        ActualizarTotal();
    }

    private static TableLayoutPanel CrearPagina(TabControl pestanas, string titulo)
    {
        var pagina = new TabPage(titulo)
        {
            AutoScroll = true,
            BackColor = Interfaz.Papel
        };
        var tabla = Interfaz.CrearTablaCampos();
        pagina.Controls.Add(tabla);
        pestanas.TabPages.Add(pagina);
        return tabla;
    }

    private static void FormatearLinea(object? sender, ListControlConvertEventArgs e)
    {
        if (e.ListItem is LineaFactura linea)
        {
            e.Value = $"{linea.Descripcion} | {linea.Cantidad} × {linea.Precio:C} = {linea.Importe:C}";
        }
    }

    private void AgregarLinea(object? sender, EventArgs e)
    {
        var linea = new LineaFactura
        {
            Descripcion = _descripcion.Text,
            Cantidad = (int)_cantidad.Value,
            Precio = _precio.Value
        };
        _listadoLineas.Items.Add(linea);
        ActualizarTotal();

        _descripcion.Clear();
        _cantidad.Value = 1;
        _precio.Value = 0;
    }

    private void ActualizarTotal() =>
        _total.Text = $"Total con IVA: {CrearFactura().Total:C}";

    private Factura CrearFactura() =>
        new()
        {
            Pagada = false,
            ClienteId = _clienteId,
            FechaEntrada = _entrada.Value,
            FechaSalida = _salida.Value,
            NumeroAlbaran = _albaran.Text,
            Nombre = _nombre.Text,
            Direccion = _direccion.Text,
            Telefono1 = _telefono1.Text,
            Telefono2 = _telefono2.Text,
            Nif = _nif.Text,
            Marca = _marca.Text,
            Modelo = _modelo.Text,
            SintomasObservados = _sintomas.Text,
            ManoObra = _manoObra.Value,
            Material = _material.Value,
            Lineas = [.. _listadoLineas.Items.Cast<LineaFactura>()],
            Notas = _notas.Text
        };

    private void ConfirmarFactura(object? sender, EventArgs e)
    {
        Factura = CrearFactura();
        DialogResult = DialogResult.OK;
    }
}
