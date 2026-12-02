using Contadeki.Models;

namespace Contadeki;

/// <summary>Recoge los datos y los conceptos de una factura para un cliente.</summary>
public sealed class FormAgregarFactura : Form
{
    private readonly int _clienteId;
    private readonly DateTimePicker _entrada = new();
    private readonly DateTimePicker _salida = new();
    private readonly TextBox _albaran = new();
    private readonly TextBox _emisor = new(), _nifEmisor = new(), _direccionEmisor = new(), _formaPago = new(), _iban = new();
    private readonly TextBox _nombre = new();
    private readonly TextBox _direccion = new() { Multiline = true, Height = 40 };
    private readonly TextBox _telefono1 = new();
    private readonly TextBox _telefono2 = new();
    private readonly TextBox _nif = new();
    private readonly TextBox _marca = new();
    private readonly TextBox _modelo = new();
    private readonly TextBox _sintomas = new() { Multiline = true, Height = 40 };
    private readonly NumericUpDown _manoObra = new() { DecimalPlaces = 2, Maximum = 10000, AccessibleName = "Mano de obra" };
    private readonly NumericUpDown _material = new() { DecimalPlaces = 2, Maximum = 10000, AccessibleName = "Material" };
    private readonly TextBox _notas = new() { Multiline = true, Height = 60 };
    private readonly TextBox _descripcion = new() { AccessibleName = "Descripción de la línea" };
    private readonly NumericUpDown _cantidad = new() { Minimum = 1, Maximum = 1000, AccessibleName = "Cantidad" };
    private readonly NumericUpDown _precio = new() { DecimalPlaces = 2, Maximum = 10000, AccessibleName = "Precio unitario" };
    private readonly ListBox _listadoLineas = new() { FormattingEnabled = true };
    private readonly Label _total = new() { AutoSize = true, Anchor = AnchorStyles.Left, ForeColor = Interfaz.Tinta };

    /// <summary>Obtiene la factura creada tras confirmar el alta.</summary>
    public Factura? Factura { get; private set; }

    /// <summary>Inicializa el formulario con los datos del cliente seleccionado.</summary>
    /// <param name="cliente">El cliente al que se asociará la factura.</param>
    public FormAgregarFactura(Cliente cliente)
    {
        _clienteId = cliente.Id;
        Text = $"Nueva factura · {cliente.Nombre}";
        ClientSize = new Size(600, 450);
        MinimumSize = new Size(420, 320);
        var pestanas = new TabControl { Dock = DockStyle.Fill };
        Controls.Add(pestanas);

        var datos = CrearPagina(pestanas, "Cliente y fechas");
        _entrada.Format = _salida.Format = DateTimePickerFormat.Short;
        Interfaz.Campo(datos, "Fecha de entrada", _entrada);
        Interfaz.Campo(datos, "Fecha de salida", _salida);
        Interfaz.Campo(datos, "Nº de albarán", _albaran);
        Interfaz.Campo(datos, "Nombre", _nombre);
        Interfaz.Campo(datos, "Dirección", _direccion);
        Interfaz.Campo(datos, "Teléfono 1", _telefono1);
        Interfaz.Campo(datos, "Teléfono 2", _telefono2);
        Interfaz.Campo(datos, "NIF", _nif);

        var conceptos = CrearPagina(pestanas, "Líneas e importes");
        Interfaz.Campo(conceptos, "Descripción", _descripcion);
        Interfaz.Campo(conceptos, "Cantidad", _cantidad);
        Interfaz.Campo(conceptos, "Precio unitario (€)", _precio);
        var agregarLinea = Interfaz.Boton("Agregar línea");
        agregarLinea.Click += AgregarLinea;
        conceptos.Controls.Add(agregarLinea, 1, conceptos.RowCount++);
        _listadoLineas.Height = 80;
        _listadoLineas.HorizontalScrollbar = true;
        _listadoLineas.Format += FormatearLinea;
        Interfaz.Campo(conceptos, "Líneas de factura", _listadoLineas);
        Interfaz.Campo(conceptos, "Mano de obra (€)", _manoObra);
        Interfaz.Campo(conceptos, "Material (€)", _material);

        var detalles = CrearPagina(pestanas, "Detalles opcionales");
        Interfaz.Campo(detalles, "Notas", _notas);
        Interfaz.Campo(detalles, "Observaciones", _sintomas);
        Interfaz.Campo(detalles, "Marca", _marca);
        Interfaz.Campo(detalles, "Modelo", _modelo);
        var pago = CrearPagina(pestanas, "Emisor y pago");
        Interfaz.Campo(pago, "Nombre del emisor", _emisor);
        Interfaz.Campo(pago, "NIF del emisor", _nifEmisor);
        Interfaz.Campo(pago, "Dirección del emisor", _direccionEmisor);
        Interfaz.Campo(pago, "Forma de pago", _formaPago);
        Interfaz.Campo(pago, "IBAN", _iban);

        var aceptar = Interfaz.Boton("Guardar factura", true);
        aceptar.Click += ConfirmarFactura;
        Interfaz.PieDialogo(this, aceptar, _total);
        _manoObra.ValueChanged += (_, _) => ActualizarTotal();
        _material.ValueChanged += (_, _) => ActualizarTotal();

        _nombre.Text = cliente.Nombre;
        _direccion.Text = cliente.Direccion;
        _telefono1.Text = cliente.Telefono1;
        _telefono2.Text = cliente.Telefono2;
        _nif.Text = cliente.NIF;
        ActualizarTotal();
    }

    private static TableLayoutPanel CrearPagina(TabControl pestanas, string titulo)
    {
        var pagina = new TabPage(titulo) { AutoScroll = true, BackColor = Color.White };
        var tabla = Interfaz.Campos();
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
            Emisor = _emisor.Text, NifEmisor = _nifEmisor.Text, DireccionEmisor = _direccionEmisor.Text,
            FormaPago = _formaPago.Text, Iban = _iban.Text,
            ClienteId = _clienteId,
            FechaEntrada = _entrada.Value,
            FechaSalida = _salida.Value,
            NumeroAlbaran = _albaran.Text,
            Nombre = _nombre.Text,
            Direccion = _direccion.Text,
            Telefono1 = _telefono1.Text,
            Telefono2 = _telefono2.Text,
            NIF = _nif.Text,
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
