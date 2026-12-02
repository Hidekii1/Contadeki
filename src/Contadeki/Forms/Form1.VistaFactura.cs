using Contadeki.Models;

namespace Contadeki;

partial class Form1
{
    private void MostrarHoja(Factura? factura)
    {
        hoja.SuspendLayout();
        try
        {
            while (hoja.Controls.Count > 0) hoja.Controls[0].Dispose();
            hoja.AutoScrollPosition = Point.Empty;
            if (factura is null)
            {
                hoja.Controls.Add(Texto("Selecciona una factura para ver el detalle."));
                return;
            }

            var cuerpo = new TableLayoutPanel { ColumnCount = 1, Dock = DockStyle.Top, AutoSize = true };
            cuerpo.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            hoja.Controls.Add(cuerpo);
            void Fila(Control control)
            {
                control.Margin = new Padding(0, 0, 0, 10);
                cuerpo.Controls.Add(control, 0, cuerpo.RowCount++);
            }

            if (EntornoActivo?.Logo is { } logo) Fila(LogoEmpresa.Vista(logo));

            var lineas = new TableLayoutPanel { ColumnCount = 4, AutoSize = true, Dock = DockStyle.Top, CellBorderStyle = TableLayoutPanelCellBorderStyle.Single };
            lineas.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            for (int i = 1; i < 4; i++) lineas.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            void Concepto(bool encabezado, params string[] valores)
            {
                int fila = lineas.RowCount++;
                for (int i = 0; i < valores.Length; i++)
                {
                    var celda = Texto(valores[i], encabezado);
                    celda.Dock = DockStyle.Fill;
                    celda.Margin = Padding.Empty;
                    celda.Padding = new Padding(4, 6, 4, 6);
                    celda.TextAlign = i == 0 ? ContentAlignment.MiddleLeft : ContentAlignment.MiddleRight;
                    celda.BackColor = encabezado ? Interfaz.Fondo : Papel;
                    lineas.Controls.Add(celda, i, fila);
                }
            }
            foreach (var fila in PlantillaFactura.Filas(factura, EntornoActivo?.Nombre ?? ""))
            {
                var c = fila.Celdas;
                switch (fila.Tipo)
                {
                    case TipoFila.Titulo:
                        var estado = Texto(c[1], true);
                        estado.BackColor = PlantillaFactura.FondoEstado(factura);
                        estado.ForeColor = Color.FromArgb(25, 50, 67);
                        estado.Padding = new Padding(6, 3, 6, 3);
                        Fila(Barra(Interfaz.Titulo(c[0]), estado));
                        break;
                    case TipoFila.Texto:
                        Fila(Texto(c[0]));
                        break;
                    case TipoFila.Destinatario:
                        Fila(new Panel { Dock = DockStyle.Top, Height = 1, BackColor = Borde });
                        var fechas = Texto(c[1]);
                        fechas.TextAlign = ContentAlignment.TopRight;
                        Fila(Barra(Texto(c[0]), fechas));
                        break;
                    case TipoFila.Columnas:
                        Fila(lineas);
                        Concepto(true, c);
                        break;
                    case TipoFila.Concepto:
                        Concepto(false, c);
                        break;
                    case TipoFila.Importe:
                        Fila(Barra(Texto(c[0]), Texto(c[1])));
                        break;
                    case TipoFila.Total:
                        Fila(Barra(Texto(c[0], true), Interfaz.Titulo(c[1])));
                        break;
                    case TipoFila.Notas:
                        var notas = Texto(c[0]);
                        notas.BackColor = Interfaz.Fondo;
                        notas.Dock = DockStyle.Fill;
                        notas.Padding = new Padding(10);
                        Fila(notas);
                        break;
                }
            }
        }
        finally { hoja.ResumeLayout(true); }
    }

    private void Exportar(bool aPdf)
    {
        if (listBoxFacturas.SelectedItem is Factura f) FormDetalleFactura.ImprimirFactura(this, f, aPdf, EntornoActivo?.Nombre ?? "", EntornoActivo?.Logo);
    }

    private void EditarCobro()
    {
        if (EntornoActivo is not { } entorno || listBoxFacturas.SelectedItem is not Factura factura) return;
        using var dialogo = new Form { Text = $"Cobro · Factura #{factura.Id}", ClientSize = new Size(380, 165),
            FormBorderStyle = FormBorderStyle.FixedDialog, MaximizeBox = false, MinimizeBox = false };
        var campos = Interfaz.Campos();
        var pagada = new CheckBox { Text = "Factura pagada", Checked = factura.Pagada == true };
        var fecha = new DateTimePicker { Format = DateTimePickerFormat.Short, ShowCheckBox = true,
            Value = factura.Vencimiento ?? DateTime.Today, Checked = factura.Vencimiento.HasValue };
        Interfaz.Campo(campos, "Estado", pagada);
        Interfaz.Campo(campos, "Vencimiento", fecha);
        dialogo.Controls.Add(campos);
        var guardar = Interfaz.Boton("Guardar", true);
        Interfaz.PieDialogo(dialogo, guardar);
        guardar.Click += (_, _) =>
        {
            DateTime? vencimiento = fecha.Checked ? fecha.Value.Date : null;
            if (!Guardar(() => _datos.GuardarCobro(entorno.Id, factura.Id, pagada.Checked, vencimiento))) return;
            factura.Pagada = pagada.Checked;
            factura.Vencimiento = vencimiento;
            dialogo.DialogResult = DialogResult.OK;
        };
        if (dialogo.ShowDialog(this) != DialogResult.OK) return;
        ActualizarFacturas();
        if (listBoxFacturas.Items.Contains(factura)) listBoxFacturas.SelectedItem = factura;
    }
}
