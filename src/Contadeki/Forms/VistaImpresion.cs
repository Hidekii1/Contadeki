using System.Drawing.Printing;

namespace Contadeki;

internal static class VistaImpresion
{
    internal static bool Confirmar(Form propietario, PrintDocument documento)
    {
        using var dialogo = new Form
        {
            Text = $"Vista previa de impresión · {documento.DocumentName}",
            ClientSize = new Size(840, 680),
            MinimumSize = new Size(560, 400),
            StartPosition = FormStartPosition.CenterParent
        };
        var vista = new PictureBox
        {
            Dock = DockStyle.Fill,
            SizeMode = PictureBoxSizeMode.Zoom,
            BackColor = Color.DimGray,
            Padding = new Padding(12),
            AccessibleName = "Página de la factura"
        };
        var impresoras = new ComboBox
        {
            DropDownStyle = ComboBoxStyle.DropDownList,
            Width = 235,
            AccessibleName = "Impresora"
        };
        foreach (string nombre in PrinterSettings.InstalledPrinters)
        {
            impresoras.Items.Add(nombre);
        }

        impresoras.SelectedItem = documento.PrinterSettings.PrinterName;
        var configurar = Interfaz.CrearBoton("Configurar página…");
        var copias = new NumericUpDown
        {
            Minimum = 1,
            Maximum = 1,
            Width = 58,
            AccessibleName = "Copias"
        };
        var color = new CheckBox
        {
            Text = "Color",
            AutoSize = true
        };
        var intercalar = new CheckBox
        {
            Text = "Intercalar",
            AutoSize = true,
            Checked = documento.PrinterSettings.Collate
        };
        var aArchivo = new CheckBox
        {
            Text = "Imprimir a archivo",
            AutoSize = true
        };
        var opciones = Interfaz.CrearBarraAcciones(impresoras, configurar, new Label
        {
            Text = "Copias",
            AutoSize = true
        },
            copias, intercalar, color, aArchivo);
        opciones.Dock = DockStyle.Top;
        var anterior = Interfaz.CrearBoton("Anterior");
        var siguiente = Interfaz.CrearBoton("Siguiente");
        var pagina = new Label
        {
            AutoSize = true,
            Anchor = AnchorStyles.Left
        };
        var imprimir = Interfaz.CrearBoton("Imprimir", true);
        imprimir.DialogResult = DialogResult.OK;
        dialogo.Controls.Add(vista);
        dialogo.Controls.Add(opciones);
        Interfaz.AgregarPieDialogo(dialogo, imprimir, anterior, pagina, siguiente);

        PreviewPageInfo[] paginas = [];
        int indice = 0;
        void Mostrar(int numero)
        {
            indice = numero;
            vista.Image = paginas[indice].Image;
            anterior.Enabled = indice > 0;
            siguiente.Enabled = indice + 1 < paginas.Length;
            pagina.Text = $"Página {indice + 1} de {paginas.Length}";
        }
        void LiberarPaginas()
        {
            vista.Image = null;
            foreach (var hoja in paginas)
            {
                hoja.Image.Dispose();
            }

            paginas = [];
        }
        void Actualizar()
        {
            LiberarPaginas();
            imprimir.Enabled = anterior.Enabled = siguiente.Enabled = false;
            var controlador = documento.PrintController;
            var previa = new PreviewPrintController
            {
                UseAntiAlias = true
            };
            try
            {
                documento.PrintController = previa;
                documento.Print();
                paginas = previa.GetPreviewPageInfo();
                if (paginas.Length == 0)
                {
                    throw new InvalidOperationException("La impresora no generó ninguna página.");
                }

                Mostrar(0);
                color.Enabled = documento.PrinterSettings.SupportsColor;
                color.Checked = color.Enabled && documento.DefaultPageSettings.Color;
                copias.Maximum = Math.Max(1, documento.PrinterSettings.MaximumCopies);
                imprimir.Enabled = true;
            }
            catch (Exception error) when (error is InvalidPrinterException or InvalidOperationException
                or System.Runtime.InteropServices.ExternalException)
            {
                paginas = previa.GetPreviewPageInfo();
                LiberarPaginas();
                pagina.Text = "Vista previa no disponible";
                MessageBox.Show(dialogo, error.Message, "Vista previa", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            finally
            {
                documento.PrintController = controlador;
            }
        }
        anterior.Click += (_, _) => Mostrar(indice - 1);
        siguiente.Click += (_, _) => Mostrar(indice + 1);
        color.Click += (_, _) =>
        {
            documento.DefaultPageSettings.Color = color.Checked;
            Actualizar();
        };
        impresoras.SelectionChangeCommitted += (_, _) =>
        {
            documento.PrinterSettings.PrinterName = impresoras.Text;
            var margenes = documento.DefaultPageSettings.Margins;
            documento.DefaultPageSettings = documento.PrinterSettings.DefaultPageSettings;
            documento.DefaultPageSettings.Margins = margenes;
            Actualizar();
        };
        configurar.Click += (_, _) =>
        {
            using var papel = new PageSetupDialog
            {
                Document = documento,
                EnableMetric = true
            };
            if (papel.ShowDialog(dialogo) != DialogResult.OK)
            {
                return;
            }

            impresoras.SelectedItem = documento.PrinterSettings.PrinterName;
            Actualizar();
        };
        dialogo.Shown += (_, _) => Actualizar();
        try
        {
            if (dialogo.ShowDialog(propietario) != DialogResult.OK)
            {
                return false;
            }

            documento.PrinterSettings.Collate = intercalar.Checked;
            documento.PrinterSettings.PrintToFile = aArchivo.Checked;
            documento.PrinterSettings.Copies = (short)copias.Value;
            return true;
        }
        finally
        {
            LiberarPaginas();
        }
    }
}
