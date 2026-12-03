namespace Contadeki;

internal static class Interfaz
{
    internal static bool Oscuro => Application.IsDarkModeEnabled;
    internal static Color Papel => Oscuro ? Color.FromArgb(43, 46, 49) : Color.White;
    internal static Color Tinta => Oscuro ? Color.WhiteSmoke : Color.FromArgb(25, 50, 67);
    internal static Color Fondo => Oscuro ? Color.FromArgb(32, 35, 38) : Color.FromArgb(239, 244, 246);
    private static readonly Color Acento = Color.FromArgb(0, 105, 101);
    private static readonly Font FuenteTitulo = new(SystemFonts.MessageBoxFont!.FontFamily, 16, FontStyle.Bold);

    internal static Label CrearTitulo(string texto) => new()
    {
        Text = texto,
        AutoSize = true,
        Font = FuenteTitulo,
        ForeColor = Tinta,
        Margin = new Padding(0, 0, 0, 10)
    };

    internal static Button CrearBoton(string texto, bool principal = false)
    {
        var boton = new Button
        {
            Text = texto,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            FlatStyle = FlatStyle.Flat,
            Padding = new Padding(8, 4, 8, 4),
            ForeColor = principal ? Color.White : Tinta,
            BackColor = principal ? Acento : Papel,
            Margin = new Padding(0, 3, 6, 3)
        };
        boton.FlatAppearance.BorderColor = principal ? Acento : Color.SlateGray;
        return boton;
    }

    internal static FlowLayoutPanel CrearBarraAcciones(params Control[] controles)
    {
        var fila = new FlowLayoutPanel
        {
            AutoSize = true,
            Dock = DockStyle.Fill,
            Margin = Padding.Empty
        };
        fila.Controls.AddRange(controles);
        return fila;
    }

    internal static TableLayoutPanel CrearTablaCampos()
    {
        var tabla = new TableLayoutPanel
        {
            ColumnCount = 2,
            AutoSize = true,
            Dock = DockStyle.Top,
            Padding = new Padding(12),
            BackColor = Interfaz.Papel
        };
        tabla.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        tabla.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        return tabla;
    }

    internal static void AgregarPieDialogo(Form formulario, Button guardar, params Control[] resumen)
    {
        var cancelar = CrearBoton("Cancelar");
        cancelar.DialogResult = DialogResult.Cancel;
        var pie = CrearBarraAcciones([guardar, cancelar, .. resumen]);
        pie.Dock = DockStyle.Bottom;
        pie.Padding = new Padding(10, 6, 10, 6);
        formulario.Controls.Add(pie);
        formulario.AcceptButton = guardar;
        formulario.CancelButton = cancelar;
        formulario.StartPosition = FormStartPosition.CenterParent;
        formulario.BackColor = Fondo;
    }

    internal static void AgregarCampo(TableLayoutPanel tabla, string etiqueta, Control control)
    {
        var fila = tabla.RowCount++;
        control.AccessibleName ??= etiqueta;
        control.Dock = DockStyle.Top;
        control.Margin = new Padding(8, 4, 4, 6);
        tabla.Controls.Add(new Label
        {
            Text = etiqueta,
            AutoSize = true,
            Anchor = AnchorStyles.Left,
            Margin = new Padding(4, 6, 8, 6)
        }, 0, fila);
        tabla.Controls.Add(control, 1, fila);
    }
}
