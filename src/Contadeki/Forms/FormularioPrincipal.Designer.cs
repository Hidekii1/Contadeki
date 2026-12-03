#nullable enable
using Contadeki.Models;

namespace Contadeki;

partial class FormularioPrincipal
{
    private static Color Papel => Interfaz.Papel;
    private static Color Borde => Interfaz.Oscuro ? Color.DimGray : Color.FromArgb(211, 221, 222);
    private static readonly Color Verde = Color.FromArgb(0, 94, 92);
    private static Color Seleccion => Interfaz.Oscuro ? Color.DarkSlateGray : Color.FromArgb(218, 231, 229);
    private static readonly Font Negrita = new(SystemFonts.MessageBoxFont!, FontStyle.Bold);
    private readonly ListBox _listaClientes = CrearLista("Clientes", 56);
    private readonly ListBox _listaFacturas = CrearLista("Facturas", 38);
    private readonly ComboBox _selectorEntornos = new()
    {
        DropDownStyle = ComboBoxStyle.DropDownList,
        AccessibleName = "Entorno activo",
        Width = 120,
        Anchor = AnchorStyles.Left,
        Margin = new Padding(6, 0, 12, 0)
    };
    private readonly TextBox _busquedaClientes = new()
    {
        PlaceholderText = "Buscar cliente o NIF…",
        AccessibleName = "Buscar cliente o NIF",
        Width = 220,
        Anchor = AnchorStyles.Right
    };
    private readonly Button _botonCrearEntorno = Interfaz.CrearBoton("Crear entorno");
    private readonly Button _botonModificarEntorno = Interfaz.CrearBoton("Renombrar");
    private readonly Button _botonEliminarEntorno = Interfaz.CrearBoton("Eliminar entorno");
    private readonly Button _botonAgregarCliente = Interfaz.CrearBoton("Nuevo cliente", true);
    private readonly Button _botonQuitarCliente = Interfaz.CrearBoton("Quitar cliente");
    private readonly Button _botonAgregarFactura = Interfaz.CrearBoton("Nueva factura", true);
    private readonly Button _botonVerFactura = Interfaz.CrearBoton("Ver detalle");
    private readonly Button _botonBorrarFactura = Interfaz.CrearBoton("Borrar factura");
    private readonly Button _botonImprimir = Interfaz.CrearBoton("Imprimir");
    private readonly Button _botonDescargarPdf = Interfaz.CrearBoton("Descargar PDF", true);
    private readonly Button _botonEditarCobro = Interfaz.CrearBoton("Editar cobro");
    private readonly Label _tituloClientes = CrearEtiqueta("Clientes", true);
    private readonly Label _tituloFacturas = CrearEtiqueta("Facturas", true);
    private readonly Label _tituloVista = CrearEtiqueta("Vista previa", true);
    private readonly Label _nombreClienteSeleccionado = CrearEtiqueta("");
    private readonly Label _facturado = Interfaz.CrearTitulo("—"), _pendiente = Interfaz.CrearTitulo("—"), _activos = Interfaz.CrearTitulo("—");
    private readonly Label _notaFacturado = CrearEtiqueta(""), _notaPendiente = CrearEtiqueta(""), _notaActivos = CrearEtiqueta("");
    private readonly Panel _hoja = new()
    {
        Dock = DockStyle.Fill,
        AutoScroll = true,
        BackColor = Papel,
        Padding = new Padding(14)
    };
    private string _filtro = "Todas";

    private void InitializeComponent()
    {
        Text = "Contadeki · Facturación";
        AutoScaleMode = AutoScaleMode.Font;
        StartPosition = FormStartPosition.CenterScreen;
        ClientSize = new Size(1180, 750);
        MinimumSize = new Size(950, 570);
        BackColor = Interfaz.Fondo;
        ForeColor = Interfaz.Tinta;

        var icono = CrearEtiqueta("▤", true);
        icono.BackColor = Verde;
        icono.Padding = new Padding(7, 5, 7, 5);
        var configurar = Interfaz.CrearBoton("Configuración");
        configurar.Click += (_, _) => Configurar();
        var cabecera = CrearBarra(Interfaz.CrearBarraAcciones(icono, CrearEtiqueta("Contadeki   /   Facturación", true)),
            Interfaz.CrearBarraAcciones(CrearEtiqueta("Entorno activo"), _selectorEntornos, _botonCrearEntorno, _botonModificarEntorno, _botonEliminarEntorno, configurar));
        cabecera.BackColor = Color.FromArgb(25, 50, 67);
        cabecera.ForeColor = Color.White;
        cabecera.Dock = DockStyle.Top;
        _botonEliminarEntorno.ForeColor = _botonQuitarCliente.ForeColor = _botonBorrarFactura.ForeColor = Interfaz.Oscuro ? Color.LightCoral : Color.Firebrick;

        var columnas = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            Padding = new Padding(12)
        };
        columnas.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 59));
        columnas.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 41));
        var izquierda = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            Margin = Padding.Empty
        };
        izquierda.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        izquierda.RowStyles.Add(new RowStyle(SizeType.Percent, 63));
        izquierda.RowStyles.Add(new RowStyle(SizeType.Percent, 37));
        columnas.Controls.Add(izquierda, 0, 0);

        var cifras = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoSize = true,
            ColumnCount = 3,
            Margin = Padding.Empty
        };
        foreach (var (nombre, valor, nota) in new[]
        {
            ("FACTURADO TOTAL", _facturado, _notaFacturado),
            ("PENDIENTE DE COBRO", _pendiente, _notaPendiente),
            ("CLIENTES ACTIVOS", _activos, _notaActivos)
        })
        {
            cifras.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f / 3));
            var tarjeta = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                AutoSize = true,
                BackColor = Papel,
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                Padding = new Padding(12),
                Margin = new Padding(3)
            };
            tarjeta.Paint += PintarBorde;
            valor.Margin = new Padding(0, 3, 0, 2);
            tarjeta.Controls.AddRange([CrearEtiqueta(nombre), valor, nota]);
            cifras.Controls.Add(tarjeta);
        }
        izquierda.Controls.Add(cifras, 0, 0);
        izquierda.Controls.Add(CrearSeccion(CrearBarra(_tituloClientes, _busquedaClientes), _listaClientes,
            CrearBarra(Interfaz.CrearBarraAcciones(_botonAgregarCliente, _botonQuitarCliente), _nombreClienteSeleccionado)), 0, 1);

        var filtros = Interfaz.CrearBarraAcciones();
        foreach (var nombre in new[]
        {
            "Todas",
            "Pagadas",
            "Pendientes",
            "Vencidas"
        })
        {
            var opcion = new RadioButton
            {
                Appearance = Appearance.Button,
                Text = nombre,
                AutoSize = true,
                FlatStyle = FlatStyle.Flat,
                Checked = nombre == _filtro,
                Margin = Padding.Empty
            };
            opcion.FlatAppearance.BorderColor = Borde;
            opcion.FlatAppearance.CheckedBackColor = Seleccion;
            opcion.CheckedChanged += (_, _) =>
            {
                if (opcion.Checked)
                {
                    _filtro = nombre;
                    ActualizarFacturas();
                }
            };
            filtros.Controls.Add(opcion);
        }
        izquierda.Controls.Add(CrearSeccion(CrearBarra(_tituloFacturas, filtros), _listaFacturas,
            Interfaz.CrearBarraAcciones(_botonAgregarFactura, _botonVerFactura, _botonBorrarFactura)), 0, 2);

        var vista = CrearSeccion(CrearBarra(_tituloVista, Interfaz.CrearBarraAcciones(_botonImprimir, _botonDescargarPdf)), _hoja, Interfaz.CrearBarraAcciones(_botonEditarCobro));
        columnas.Controls.Add(vista, 1, 0);
        Controls.Add(columnas);
        Controls.Add(cabecera);
        _listaClientes.DrawItem += DibujarFila;
        _listaFacturas.DrawItem += DibujarFila;
    }

    private static Label CrearEtiqueta(string texto, bool negrita = false) => new()
    {
        Text = texto,
        AutoSize = true,
        Anchor = AnchorStyles.Left,
        Font = negrita ? Negrita : SystemFonts.MessageBoxFont,
        UseMnemonic = false
    };

    private static TableLayoutPanel CrearBarra(Control inicio, Control fin)
    {
        foreach (var control in new[]
        {
            inicio,
            fin
        }.OfType<FlowLayoutPanel>())
        {
            control.WrapContents = false;
            control.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            control.Dock = DockStyle.None;
            control.Anchor = AnchorStyles.Left;
        }
        var barra = new TableLayoutPanel
        {
            AutoSize = true,
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            Margin = Padding.Empty,
            Padding = new Padding(8, 5, 6, 5)
        };
        barra.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        barra.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        barra.Controls.Add(inicio, 0, 0);
        barra.Controls.Add(fin, 1, 0);
        return barra;
    }

    private static ListBox CrearLista(string nombre, int alto) => new()
    {
        AccessibleName = nombre,
        Dock = DockStyle.Fill,
        BorderStyle = BorderStyle.None,
        DrawMode = DrawMode.OwnerDrawFixed,
        ItemHeight = alto,
        IntegralHeight = false,
        Margin = Padding.Empty
    };

    private static TableLayoutPanel CrearSeccion(Control cabecera, Control contenido, Control pie)
    {
        var panel = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 3,
            BackColor = Papel,
            Padding = new Padding(1),
            Margin = new Padding(3, 6, 3, 3)
        };
        panel.Paint += PintarBorde;
        panel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        panel.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        panel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        pie.BackColor = Interfaz.Fondo;
        pie.Padding = new Padding(8, 4, 4, 4);
        panel.Controls.Add(cabecera, 0, 0);
        panel.Controls.Add(contenido, 0, 1);
        panel.Controls.Add(pie, 0, 2);
        return panel;
    }

    private void DibujarFila(object? sender, DrawItemEventArgs e)
    {
        if (sender is not ListBox lista || e.Index < 0 || e.Index >= lista.Items.Count)
        {
            return;
        }

        var marcada = e.State.HasFlag(DrawItemState.Selected);
        var limites = e.Bounds;
        using var fondo = new SolidBrush(marcada ? Seleccion : Papel);
        e.Graphics.FillRectangle(fondo, limites);
        if (marcada)
        {
            using var acento = new SolidBrush(Verde);
            e.Graphics.FillRectangle(acento, limites.X, limites.Y, 4, limites.Height);
        }
        var formatoTexto = TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix;
        var area = Rectangle.Inflate(limites, -12, -2);
        string derecha;
        if (lista.Items[e.Index] is Cliente cliente)
        {
            int cantidad = EntornoActivo?.Facturas.Count(factura => factura.ClienteId == cliente.Id) ?? 0;
            derecha = cantidad == 1 ? "1 factura" : $"{cantidad} facturas";
            var linea = new Rectangle(area.X, area.Y, Math.Max(1, area.Width - 95), area.Height / 2);
            TextRenderer.DrawText(e.Graphics, cliente.Nombre, Negrita, linea, Interfaz.Tinta, formatoTexto);
            linea.Offset(0, linea.Height);
            TextRenderer.DrawText(e.Graphics, $"{cliente.Nif}   ·   {cliente.Email}", Font, linea, Interfaz.Oscuro ? Color.Gainsboro : Color.DarkSlateGray, formatoTexto);
        }
        else if (lista.Items[e.Index] is Factura factura)
        {
            derecha = $"{factura.Total:C}";
            var linea = new Rectangle(area.X, area.Y, Math.Max(1, area.Width - 100), area.Height);
            var numero = $"#{factura.Id}    {factura.FechaEntrada:dd/MM/yyyy}";
            TextRenderer.DrawText(e.Graphics, numero, Font, linea, Interfaz.Tinta, formatoTexto);
            var textoEstado = factura.EstadoCobro;
            var ancho = TextRenderer.MeasureText(e.Graphics, textoEstado, Negrita).Width + 10;
            var etiqueta = new Rectangle(linea.X + TextRenderer.MeasureText(e.Graphics, numero, Font).Width + 8,
                linea.Y + (linea.Height - Font.Height - 6) / 2, ancho, Font.Height + 6);
            if (etiqueta.Right <= linea.Right)
            {
                using var color = new SolidBrush(factura.Pagada == true ? Color.Honeydew : Color.OldLace);
                e.Graphics.FillRectangle(color, etiqueta);
                TextRenderer.DrawText(e.Graphics, textoEstado, Negrita, etiqueta, Color.FromArgb(25, 50, 67), formatoTexto | TextFormatFlags.HorizontalCenter);
            }
        }
        else
        {
            return;
        }

        TextRenderer.DrawText(e.Graphics, derecha, Font, area, Interfaz.Tinta, formatoTexto | TextFormatFlags.Right);
        using var borde = new Pen(Borde);
        e.Graphics.DrawLine(borde, limites.Left, limites.Bottom - 1, limites.Right, limites.Bottom - 1);
        e.DrawFocusRectangle();
    }

    private static void PintarBorde(object? sender, PaintEventArgs e)
    {
        if (sender is Control panel)
        {
            ControlPaint.DrawBorder(e.Graphics, panel.ClientRectangle, Borde, ButtonBorderStyle.Solid);
        }
    }
}
