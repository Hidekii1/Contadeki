#nullable enable
using Contadeki.Models;

namespace Contadeki;

partial class Form1
{
    private static Color Papel => Interfaz.Papel;
    private static Color Borde => Interfaz.Oscuro ? Color.DimGray : Color.FromArgb(211, 221, 222);
    private static readonly Color Verde = Color.FromArgb(0, 94, 92);
    private static Color Seleccion => Interfaz.Oscuro ? Color.DarkSlateGray : Color.FromArgb(218, 231, 229);
    private static readonly Font Negrita = new(SystemFonts.MessageBoxFont!, FontStyle.Bold);
    private readonly ListBox listBoxClientes = CrearLista("Clientes", 56);
    private readonly ListBox listBoxFacturas = CrearLista("Facturas", 38);
    private readonly ComboBox comboEntornos = new()
    {
        DropDownStyle = ComboBoxStyle.DropDownList, AccessibleName = "Entorno activo",
        Width = 120, Anchor = AnchorStyles.Left, Margin = new Padding(6, 0, 12, 0)
    };
    private readonly TextBox buscar = new() { PlaceholderText = "Buscar cliente o NIF…", AccessibleName = "Buscar cliente o NIF", Width = 220, Anchor = AnchorStyles.Right };
    private readonly Button btnCrearEntorno = Interfaz.Boton("Crear entorno");
    private readonly Button btnModificarEntorno = Interfaz.Boton("Renombrar");
    private readonly Button btnEliminarEntorno = Interfaz.Boton("Eliminar entorno");
    private readonly Button btnAgregarCliente = Interfaz.Boton("Nuevo cliente", true);
    private readonly Button btnQuitarCliente = Interfaz.Boton("Quitar cliente");
    private readonly Button btnAgregarFactura = Interfaz.Boton("Nueva factura", true);
    private readonly Button btnVerFactura = Interfaz.Boton("Ver detalle");
    private readonly Button btnBorrarFactura = Interfaz.Boton("Borrar factura");
    private readonly Button imprimir = Interfaz.Boton("Imprimir");
    private readonly Button pdf = Interfaz.Boton("Descargar PDF", true);
    private readonly Button cobro = Interfaz.Boton("Editar cobro");
    private readonly Label tituloClientes = Texto("Clientes", true);
    private readonly Label tituloFacturas = Texto("Facturas", true);
    private readonly Label tituloVista = Texto("Vista previa", true);
    private readonly Label seleccionado = Texto("");
    private readonly Label facturado = Interfaz.Titulo("—"), pendiente = Interfaz.Titulo("—"), activos = Interfaz.Titulo("—");
    private readonly Label notaFacturado = Texto(""), notaPendiente = Texto(""), notaActivos = Texto("");
    private readonly Panel hoja = new() { Dock = DockStyle.Fill, AutoScroll = true, BackColor = Papel, Padding = new Padding(14) };
    private string filtro = "Todas";

    private void InitializeComponent()
    {
        Text = "Contadeki · Facturación";
        AutoScaleMode = AutoScaleMode.Font;
        StartPosition = FormStartPosition.CenterScreen;
        ClientSize = new Size(1180, 750);
        MinimumSize = new Size(950, 570);
        BackColor = Interfaz.Fondo;
        ForeColor = Interfaz.Tinta;

        var icono = Texto("▤", true);
        icono.BackColor = Verde;
        icono.Padding = new Padding(7, 5, 7, 5);
        var configurar = Interfaz.Boton("Configuración");
        configurar.Click += (_, _) => Configurar();
        var cabecera = Barra(Interfaz.Acciones(icono, Texto("Contadeki   /   Facturación", true)),
            Interfaz.Acciones(Texto("Entorno activo"), comboEntornos, btnCrearEntorno, btnModificarEntorno, btnEliminarEntorno, configurar));
        cabecera.BackColor = Color.FromArgb(25, 50, 67);
        cabecera.ForeColor = Color.White;
        cabecera.Dock = DockStyle.Top;
        btnEliminarEntorno.ForeColor = btnQuitarCliente.ForeColor = btnBorrarFactura.ForeColor = Interfaz.Oscuro ? Color.LightCoral : Color.Firebrick;

        var columnas = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, Padding = new Padding(12) };
        columnas.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 59));
        columnas.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 41));
        var izquierda = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, Margin = Padding.Empty };
        izquierda.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        izquierda.RowStyles.Add(new RowStyle(SizeType.Percent, 63));
        izquierda.RowStyles.Add(new RowStyle(SizeType.Percent, 37));
        columnas.Controls.Add(izquierda, 0, 0);

        var cifras = new TableLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, ColumnCount = 3, Margin = Padding.Empty };
        foreach (var (nombre, valor, nota) in new[] {
            ("FACTURADO TOTAL", facturado, notaFacturado),
            ("PENDIENTE DE COBRO", pendiente, notaPendiente),
            ("CLIENTES ACTIVOS", activos, notaActivos) })
        {
            cifras.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f / 3));
            var tarjeta = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, BackColor = Papel,
                FlowDirection = FlowDirection.TopDown, WrapContents = false, Padding = new Padding(12),
                Margin = new Padding(3) };
            tarjeta.Paint += PintarBorde;
            valor.Margin = new Padding(0, 3, 0, 2);
            tarjeta.Controls.AddRange([Texto(nombre), valor, nota]);
            cifras.Controls.Add(tarjeta);
        }
        izquierda.Controls.Add(cifras, 0, 0);
        izquierda.Controls.Add(Seccion(Barra(tituloClientes, buscar), listBoxClientes,
            Barra(Interfaz.Acciones(btnAgregarCliente, btnQuitarCliente), seleccionado)), 0, 1);

        var filtros = Interfaz.Acciones();
        foreach (var nombre in new[] { "Todas", "Pagadas", "Pendientes", "Vencidas" })
        {
            var opcion = new RadioButton { Appearance = Appearance.Button, Text = nombre, AutoSize = true,
                FlatStyle = FlatStyle.Flat, Checked = nombre == filtro, Margin = Padding.Empty };
            opcion.FlatAppearance.BorderColor = Borde;
            opcion.FlatAppearance.CheckedBackColor = Seleccion;
            opcion.CheckedChanged += (_, _) => { if (opcion.Checked) { filtro = nombre; ActualizarFacturas(); } };
            filtros.Controls.Add(opcion);
        }
        izquierda.Controls.Add(Seccion(Barra(tituloFacturas, filtros), listBoxFacturas,
            Interfaz.Acciones(btnAgregarFactura, btnVerFactura, btnBorrarFactura)), 0, 2);

        var vista = Seccion(Barra(tituloVista, Interfaz.Acciones(imprimir, pdf)), hoja, Interfaz.Acciones(cobro));
        columnas.Controls.Add(vista, 1, 0);
        Controls.Add(columnas);
        Controls.Add(cabecera);
        listBoxClientes.DrawItem += DibujarFila;
        listBoxFacturas.DrawItem += DibujarFila;
    }

    private static Label Texto(string texto, bool negrita = false) => new()
    {
        Text = texto, AutoSize = true, Anchor = AnchorStyles.Left,
        Font = negrita ? Negrita : SystemFonts.MessageBoxFont, UseMnemonic = false
    };

    private static TableLayoutPanel Barra(Control inicio, Control fin)
    {
        foreach (var control in new[] { inicio, fin }.OfType<FlowLayoutPanel>())
        {
            control.WrapContents = false;
            control.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            control.Dock = DockStyle.None;
            control.Anchor = AnchorStyles.Left;
        }
        var barra = new TableLayoutPanel { AutoSize = true, Dock = DockStyle.Fill, ColumnCount = 2,
            Margin = Padding.Empty, Padding = new Padding(8, 5, 6, 5) };
        barra.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        barra.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        barra.Controls.Add(inicio, 0, 0);
        barra.Controls.Add(fin, 1, 0);
        return barra;
    }

    private static ListBox CrearLista(string nombre, int alto) => new()
    {
        AccessibleName = nombre, Dock = DockStyle.Fill, BorderStyle = BorderStyle.None, DrawMode = DrawMode.OwnerDrawFixed,
        ItemHeight = alto, IntegralHeight = false, Margin = Padding.Empty
    };

    private static TableLayoutPanel Seccion(Control cabecera, Control contenido, Control pie)
    {
        var panel = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3, BackColor = Papel,
            Padding = new Padding(1), Margin = new Padding(3, 6, 3, 3) };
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
        if (sender is not ListBox lista || e.Index < 0 || e.Index >= lista.Items.Count) return;
        var marcada = e.State.HasFlag(DrawItemState.Selected);
        var r = e.Bounds;
        using var fondo = new SolidBrush(marcada ? Seleccion : Papel);
        e.Graphics.FillRectangle(fondo, r);
        if (marcada) { using var acento = new SolidBrush(Verde); e.Graphics.FillRectangle(acento, r.X, r.Y, 4, r.Height); }
        var flags = TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix;
        var area = Rectangle.Inflate(r, -12, -2);
        string derecha;
        if (lista.Items[e.Index] is Cliente c)
        {
            int cantidad = EntornoActivo?.Facturas.Count(f => f.ClienteId == c.Id) ?? 0;
            derecha = cantidad == 1 ? "1 factura" : $"{cantidad} facturas";
            var linea = new Rectangle(area.X, area.Y, Math.Max(1, area.Width - 95), area.Height / 2);
            TextRenderer.DrawText(e.Graphics, c.Nombre, Negrita, linea, Interfaz.Tinta, flags);
            linea.Offset(0, linea.Height);
            TextRenderer.DrawText(e.Graphics, $"{c.NIF}   ·   {c.Email}", Font, linea, Interfaz.Oscuro ? Color.Gainsboro : Color.DarkSlateGray, flags);
        }
        else if (lista.Items[e.Index] is Factura f)
        {
            derecha = $"{f.Total:C}";
            var linea = new Rectangle(area.X, area.Y, Math.Max(1, area.Width - 100), area.Height);
            var numero = $"#{f.Id}    {f.FechaEntrada:dd/MM/yyyy}";
            TextRenderer.DrawText(e.Graphics, numero, Font, linea, Interfaz.Tinta, flags);
            var textoEstado = f.EstadoCobro;
            var ancho = TextRenderer.MeasureText(e.Graphics, textoEstado, Negrita).Width + 10;
            var etiqueta = new Rectangle(linea.X + TextRenderer.MeasureText(e.Graphics, numero, Font).Width + 8,
                linea.Y + (linea.Height - Font.Height - 6) / 2, ancho, Font.Height + 6);
            if (etiqueta.Right <= linea.Right)
            {
                using var color = new SolidBrush(f.Pagada == true ? Color.Honeydew : Color.OldLace);
                e.Graphics.FillRectangle(color, etiqueta);
                TextRenderer.DrawText(e.Graphics, textoEstado, Negrita, etiqueta, Color.FromArgb(25, 50, 67), flags | TextFormatFlags.HorizontalCenter);
            }
        }
        else return;
        TextRenderer.DrawText(e.Graphics, derecha, Font, area, Interfaz.Tinta, flags | TextFormatFlags.Right);
        using var borde = new Pen(Borde);
        e.Graphics.DrawLine(borde, r.Left, r.Bottom - 1, r.Right, r.Bottom - 1);
        e.DrawFocusRectangle();
    }

    private static void PintarBorde(object? sender, PaintEventArgs e)
    {
        if (sender is Control panel)
            ControlPaint.DrawBorder(e.Graphics, panel.ClientRectangle, Borde, ButtonBorderStyle.Solid);
    }
}
