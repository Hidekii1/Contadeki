using Simafich2.Models;

namespace Simafich2;

/// <summary>Recoge los datos y los conceptos de una factura para un cliente.</summary>
public sealed class FormAgregarFactura : Form
{
    private readonly int _clienteId;
    private readonly DateTimePicker _entrada = new();
    private readonly DateTimePicker _salida = new();
    private readonly TextBox _albaran = new();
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
    private readonly Label _total = new() { AutoSize = true, Left = 110, Top = 644 };

    /// <summary>Obtiene la factura creada tras confirmar el alta.</summary>
    public Factura? Factura { get; private set; }

    /// <summary>Inicializa el formulario con los datos del cliente seleccionado.</summary>
    /// <param name="cliente">El cliente al que se asociará la factura.</param>
    public FormAgregarFactura(Cliente cliente)
    {
        _clienteId = cliente.Id;
        Text = $"Nueva Factura para {cliente.Nombre}";
        ClientSize = new Size(580, 680);
        AutoScroll = true;

        AgregarCampo("Fecha entrada", _entrada, 10, 20, 150);
        AgregarCampo("Fecha salida", _salida, 200, 20, 150);
        AgregarCampo("Nº Albarán", _albaran, 10, 70, 150);
        AgregarCampo("Nombre", _nombre, 200, 70, 150);
        AgregarCampo("Dirección", _direccion, 10, 120, 340);
        AgregarCampo("Teléfono 1", _telefono1, 10, 190, 150);
        AgregarCampo("Teléfono 2", _telefono2, 200, 190, 150);
        AgregarCampo("N.I.F.", _nif, 10, 240, 150);
        AgregarCampo("Marca", _marca, 200, 240, 150);
        AgregarCampo("Modelo", _modelo, 400, 240, 150);
        AgregarCampo("Síntomas observados", _sintomas, 10, 290, 540);
        AgregarCampo("Mano de obra (€)", _manoObra, 10, 360, 100);
        AgregarCampo("Material (€)", _material, 200, 360, 100);

        AgregarCampo("Líneas de factura", _descripcion, 10, 410, 250);
        _cantidad.SetBounds(270, 430, 60, _cantidad.Height);
        _precio.SetBounds(340, 430, 80, _precio.Height);
        var agregarLinea = new Button { Text = "Agregar línea", AutoSize = true, Top = 430, Left = 430 };
        agregarLinea.Click += AgregarLinea;
        _listadoLineas.SetBounds(10, 460, 540, 80);
        _listadoLineas.Format += FormatearLinea;
        Controls.AddRange([_cantidad, _precio, agregarLinea, _listadoLineas]);

        AgregarCampo("Notas", _notas, 10, 550, 540);
        var aceptar = new Button { Text = "Aceptar", Top = 640, Left = 10 };
        aceptar.Click += ConfirmarFactura;
        Controls.AddRange([aceptar, _total]);
        _manoObra.ValueChanged += (_, _) => ActualizarTotal();
        _material.ValueChanged += (_, _) => ActualizarTotal();

        _nombre.Text = cliente.Nombre;
        _direccion.Text = cliente.Direccion;
        _telefono1.Text = cliente.Telefono1;
        _telefono2.Text = cliente.Telefono2;
        _nif.Text = cliente.NIF;
        ActualizarTotal();
    }

    private void AgregarCampo(string etiqueta, Control campo, int left, int top, int ancho)
    {
        campo.SetBounds(left, top + 20, ancho, campo.Height);
        Controls.Add(new Label { Text = etiqueta, Top = top, Left = left, AutoSize = true });
        Controls.Add(campo);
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
