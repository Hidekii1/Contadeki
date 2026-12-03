namespace Contadeki;

partial class FormularioPrincipal
{
    private void Configurar()
    {
        var entorno = EntornoActivo;
        var temaActual = Application.ColorMode;
        SystemColorMode[] modos = [SystemColorMode.System, SystemColorMode.Classic, SystemColorMode.Dark];
        using var dialogo = new Form
        {
            Text = "Configuración",
            ClientSize = new Size(510, 270),
            FormBorderStyle = FormBorderStyle.FixedDialog,
            MaximizeBox = false,
            MinimizeBox = false
        };
        var campos = Interfaz.CrearTablaCampos();
        dialogo.Controls.Add(campos);
        var tema = new ComboBox
        {
            DropDownStyle = ComboBoxStyle.DropDownList
        };
        tema.Items.AddRange(["Predeterminado del sistema", "Claro", "Oscuro"]);
        tema.SelectedIndex = Array.IndexOf(modos, temaActual);
        Interfaz.AgregarCampo(campos, "Tema del programa", tema);

        var logo = entorno?.Logo;
        var vista = LogoEmpresa.CrearVista(logo);
        Interfaz.AgregarCampo(campos, "Logo de Empresa", vista);
        var elegir = Interfaz.CrearBoton("Elegir imagen…");
        var quitar = Interfaz.CrearBoton("Quitar logo");
        elegir.Enabled = entorno is not null;
        quitar.Enabled = logo is not null;
        campos.Controls.Add(Interfaz.CrearBarraAcciones(elegir, quitar), 1, campos.RowCount++);
        void CambiarLogo(byte[]? nuevo)
        {
            var imagen = LogoEmpresa.Abrir(nuevo);
            vista.Image?.Dispose();
            vista.Image = imagen;
            logo = nuevo;
            quitar.Enabled = nuevo is not null;
        }
        quitar.Click += (_, _) => CambiarLogo(null);
        elegir.Click += (_, _) =>
        {
            using var archivo = new OpenFileDialog
            {
                Filter = "Imágenes PNG o JPEG|*.png;*.jpg;*.jpeg"
            };
            if (archivo.ShowDialog(dialogo) != DialogResult.OK)
            {
                return;
            }

            try
            {
                CambiarLogo(LogoEmpresa.Importar(archivo.FileName));
            }
            catch (Exception error) when (error is IOException or InvalidDataException or ArgumentException or
                UnauthorizedAccessException or OutOfMemoryException or System.Runtime.InteropServices.ExternalException)
            {
                MessageBox.Show(dialogo, $"No se pudo cargar el logo.\n{error.Message}", "Logo de empresa",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        };

        var guardar = Interfaz.CrearBoton("Guardar", true);
        Interfaz.AgregarPieDialogo(dialogo, guardar);
        tema.SelectedIndexChanged += (_, _) => guardar.Text = modos[tema.SelectedIndex] == temaActual
            ? "Guardar" : "Guardar y reiniciar";
        guardar.Click += (_, _) =>
        {
            int? id = logo == entorno?.Logo ? null : entorno?.Id;
            if (Guardar(() => _datos.GuardarConfiguracion(modos[tema.SelectedIndex], id, logo)))
            {
                dialogo.DialogResult = DialogResult.OK;
            }
        };
        if (dialogo.ShowDialog(this) != DialogResult.OK)
        {
            return;
        }

        if (entorno is not null)
        {
            entorno.Logo = logo;
        }

        if (temaActual != modos[tema.SelectedIndex])
        {
            Application.Restart();
        }
        else
        {
            ActualizarVista();
        }
    }
}
