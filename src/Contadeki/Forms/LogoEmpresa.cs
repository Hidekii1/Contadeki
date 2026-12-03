using System.Drawing.Drawing2D;
using System.Drawing.Imaging;

namespace Contadeki;

internal static class LogoEmpresa
{
    internal static byte[] Importar(string ruta)
    {
        using var archivo = File.OpenRead(ruta);
        if (archivo.Length > 10 * 1024 * 1024)
        {
            throw new InvalidDataException("Elige una imagen de hasta 10 MB.");
        }

        using var imagen = Image.FromStream(archivo, useEmbeddedColorManagement: false, validateImageData: false);
        if ((imagen.RawFormat.Guid != ImageFormat.Png.Guid && imagen.RawFormat.Guid != ImageFormat.Jpeg.Guid)
            || (long)imagen.Width * imagen.Height > 24_000_000)
        {
            throw new InvalidDataException("Elige una imagen PNG o JPEG de hasta 24 megapíxeles.");
        }

        var escala = Math.Min(1d, Math.Min(900d / imagen.Width, 450d / imagen.Height));
        using var copia = new Bitmap(Math.Max(1, (int)Math.Round(imagen.Width * escala)),
            Math.Max(1, (int)Math.Round(imagen.Height * escala)));
        using (var graficos = Graphics.FromImage(copia))
        {
            graficos.InterpolationMode = InterpolationMode.HighQualityBicubic;
            graficos.DrawImage(imagen, 0, 0, copia.Width, copia.Height);
        }
        using var salida = new MemoryStream();
        copia.Save(salida, ImageFormat.Png);
        return salida.ToArray();
    }

    internal static Bitmap? Abrir(byte[]? logo)
    {
        if (logo is null)
        {
            return null;
        }

        using var datos = new MemoryStream(logo);
        using var imagen = Image.FromStream(datos);
        return new Bitmap(imagen);
    }

    internal static PictureBox CrearVista(byte[]? logo)
    {
        var vista = new PictureBox
        {
            Size = new Size(160, 68),
            SizeMode = PictureBoxSizeMode.Zoom,
            AccessibleName = "Logotipo de la empresa",
            Image = Abrir(logo)
        };
        vista.Disposed += (_, _) => vista.Image?.Dispose();
        return vista;
    }
}
