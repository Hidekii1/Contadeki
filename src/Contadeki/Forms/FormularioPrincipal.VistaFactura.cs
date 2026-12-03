using Contadeki.Models;

namespace Contadeki;

partial class FormularioPrincipal
{
    private void MostrarHoja(Factura? factura)
    {
        _hoja.SuspendLayout();
        try
        {
            while (_hoja.Controls.Count > 0)
            {
                _hoja.Controls[0].Dispose();
            }

            _hoja.AutoScrollPosition = Point.Empty;
            if (factura is null)
            {
                _hoja.Controls.Add(CrearEtiqueta("Selecciona una factura para ver el detalle."));
                return;
            }

            var cuerpo = new TableLayoutPanel
            {
                ColumnCount = 1,
                Dock = DockStyle.Top,
                AutoSize = true
            };
            cuerpo.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            _hoja.Controls.Add(cuerpo);
            void AgregarFila(Control control)
            {
                control.Margin = new Padding(0, 0, 0, 10);
                cuerpo.Controls.Add(control, 0, cuerpo.RowCount++);
            }

            if (EntornoActivo?.Logo is { } logo)
            {
                AgregarFila(LogoEmpresa.CrearVista(logo));
            }

            var lineas = new TableLayoutPanel
            {
                ColumnCount = 4,
                AutoSize = true,
                Dock = DockStyle.Top,
                CellBorderStyle = TableLayoutPanelCellBorderStyle.Single
            };
            lineas.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            for (int i = 1; i < 4; i++)
            {
                lineas.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            }

            void AgregarConcepto(bool encabezado, params string[] valores)
            {
                int fila = lineas.RowCount++;
                for (int i = 0; i < valores.Length; i++)
                {
                    var celda = CrearEtiqueta(valores[i], encabezado);
                    celda.Dock = DockStyle.Fill;
                    celda.Margin = Padding.Empty;
                    celda.Padding = new Padding(4, 6, 4, 6);
                    celda.TextAlign = i == 0 ? ContentAlignment.MiddleLeft : ContentAlignment.MiddleRight;
                    celda.BackColor = encabezado ? Interfaz.Fondo : Papel;
                    lineas.Controls.Add(celda, i, fila);
                }
            }
            foreach (var fila in PlantillaFactura.GenerarFilas(factura, EntornoActivo?.Nombre ?? ""))
            {
                var celdas = fila.Celdas;
                switch (fila.Tipo)
                {
                    case TipoFila.Titulo:
                        var estado = CrearEtiqueta(celdas[1], true);
                        estado.BackColor = PlantillaFactura.ObtenerFondoEstado(factura);
                        estado.ForeColor = Color.FromArgb(25, 50, 67);
                        estado.Padding = new Padding(6, 3, 6, 3);
                        AgregarFila(CrearBarra(Interfaz.CrearTitulo(celdas[0]), estado));
                        break;
                    case TipoFila.Texto:
                        AgregarFila(CrearEtiqueta(celdas[0]));
                        break;
                    case TipoFila.Destinatario:
                        AgregarFila(new Panel
                        {
                            Dock = DockStyle.Top,
                            Height = 1,
                            BackColor = Borde
                        });
                        var fechas = CrearEtiqueta(celdas[1]);
                        fechas.TextAlign = ContentAlignment.TopRight;
                        AgregarFila(CrearBarra(CrearEtiqueta(celdas[0]), fechas));
                        break;
                    case TipoFila.Columnas:
                        AgregarFila(lineas);
                        AgregarConcepto(true, celdas);
                        break;
                    case TipoFila.Concepto:
                        AgregarConcepto(false, celdas);
                        break;
                    case TipoFila.Importe:
                        AgregarFila(CrearBarra(CrearEtiqueta(celdas[0]), CrearEtiqueta(celdas[1])));
                        break;
                    case TipoFila.Total:
                        AgregarFila(CrearBarra(CrearEtiqueta(celdas[0], true), Interfaz.CrearTitulo(celdas[1])));
                        break;
                    case TipoFila.Notas:
                        var notas = CrearEtiqueta(celdas[0]);
                        notas.BackColor = Interfaz.Fondo;
                        notas.Dock = DockStyle.Fill;
                        notas.Padding = new Padding(10);
                        AgregarFila(notas);
                        break;
                }
            }
        }
        finally
        {
            _hoja.ResumeLayout(true);
        }
    }

    private void Exportar(bool aPdf)
    {
        if (_listaFacturas.SelectedItem is Factura factura)
        {
            FormDetalleFactura.Imprimir(this, factura, aPdf, EntornoActivo?.Nombre ?? "", EntornoActivo?.Logo);
        }
    }

    private void EditarCobro()
    {
        if (EntornoActivo is not { } entorno || _listaFacturas.SelectedItem is not Factura factura)
        {
            return;
        }

        using var dialogo = new Form
        {
            Text = $"Cobro · Factura #{factura.Id}",
            ClientSize = new Size(380, 165),
            FormBorderStyle = FormBorderStyle.FixedDialog,
            MaximizeBox = false,
            MinimizeBox = false
        };
        var campos = Interfaz.CrearTablaCampos();
        var pagada = new CheckBox
        {
            Text = "Factura pagada",
            Checked = factura.Pagada == true
        };
        var fecha = new DateTimePicker
        {
            Format = DateTimePickerFormat.Short,
            ShowCheckBox = true,
            Value = factura.Vencimiento ?? DateTime.Today,
            Checked = factura.Vencimiento.HasValue
        };
        Interfaz.AgregarCampo(campos, "Estado", pagada);
        Interfaz.AgregarCampo(campos, "Vencimiento", fecha);
        dialogo.Controls.Add(campos);
        var guardar = Interfaz.CrearBoton("Guardar", true);
        Interfaz.AgregarPieDialogo(dialogo, guardar);
        guardar.Click += (_, _) =>
        {
            DateTime? vencimiento = fecha.Checked ? fecha.Value.Date : null;
            if (!Guardar(() => _datos.GuardarCobro(entorno.Id, factura.Id, pagada.Checked, vencimiento)))
            {
                return;
            }

            factura.Pagada = pagada.Checked;
            factura.Vencimiento = vencimiento;
            dialogo.DialogResult = DialogResult.OK;
        };
        if (dialogo.ShowDialog(this) != DialogResult.OK)
        {
            return;
        }

        ActualizarFacturas();
        if (_listaFacturas.Items.Contains(factura))
        {
            _listaFacturas.SelectedItem = factura;
        }
    }
}
