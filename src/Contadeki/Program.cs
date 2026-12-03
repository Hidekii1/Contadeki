namespace Contadeki
{
    internal static class Program
    {
        /// <summary>
        ///  The main entry point for the application.
        /// </summary>
        [STAThread]
        static void Main()
        {
            // To customize application configuration such as set high DPI settings or default font,
            // see https://aka.ms/applicationconfiguration.
            ApplicationConfiguration.Initialize();
            try
            {
                var datos = new Data.BaseDatos(Data.BaseDatos.RutaPredeterminada);
                datos.Inicializar();
                Application.SetColorMode(datos.LeerTema());
                using var formulario = new FormularioPrincipal(datos, inicializada: true);
                Application.Run(formulario);
            }
            catch (Exception error) when (error is Microsoft.Data.Sqlite.SqliteException or IOException
                or InvalidDataException or UnauthorizedAccessException)
            {
                MessageBox.Show($"No se pudo abrir la base de datos.\n{error.Message}", "Contadeki",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}
