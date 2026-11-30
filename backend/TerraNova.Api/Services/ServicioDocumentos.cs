using SkiaSharp;

namespace TerraNova.Api.Services
{
    // Documentos de las propiedades (folio real, titulos, planos...).
    //
    // - El ORIGINAL se guarda fuera de wwwroot (carpeta "Documentos:Carpeta"): nunca hay una URL publica.
    // - Solo se muestra a traves de la API, re-dibujado con una marca de agua diagonal que dice que la copia
    //   no tiene validez legal, quien la esta viendo y cuando. Asi una captura que circule no sirve como
    //   documento y se sabe de donde salio.
    // - Al re-codificar se pierden los metadatos EXIF (ubicacion GPS del celular, etc.).
    public class ServicioDocumentos
    {
        public const long TamanoMaximo = 8 * 1024 * 1024;
        public const int MaximoPorPropiedad = 10;
        private const int LadoMaximo = 2000;          // px: suficiente para leer un documento
        private const string TextoMarca = "TERRANOVA · SOLO PARA VERIFICACIÓN · SIN VALIDEZ LEGAL";

        private readonly string Carpeta;
        private readonly SKTypeface Fuente;

        public ServicioDocumentos(IConfiguration Config, IWebHostEnvironment Entorno)
        {
            Carpeta = Path.GetFullPath(Config["Documentos:Carpeta"]
                ?? Path.Combine(Entorno.ContentRootPath, "AlmacenPrivado", "documentos"));
            Directory.CreateDirectory(Carpeta);

            // Fuente incluida en el proyecto: los servidores Linux minimos no traen fuentes instaladas
            var RutaFuente = Path.Combine(AppContext.BaseDirectory, "Recursos", "OpenSans-Semibold.ttf");
            Fuente = SKTypeface.FromFile(RutaFuente) ?? SKTypeface.Default;
        }

        // Valida que sea una imagen real (por sus primeros bytes, no por la extension) y la guarda.
        // Devuelve el nombre interno del archivo.
        public async Task<string> Guardar(IFormFile Archivo)
        {
            if (Archivo.Length == 0 || Archivo.Length > TamanoMaximo)
                throw new InvalidOperationException("El documento debe pesar entre 1 byte y 8 MB");

            using var Memoria = new MemoryStream();
            await Archivo.CopyToAsync(Memoria);
            return await GuardarBytes(Memoria.ToArray());
        }

        // Misma validacion para bytes generados en el servidor (datos de demostracion)
        public async Task<string> GuardarBytes(byte[] Bytes)
        {
            if (Bytes.Length == 0 || Bytes.Length > TamanoMaximo)
                throw new InvalidOperationException("El documento debe pesar entre 1 byte y 8 MB");
            if (ServicioImagenes.DetectarTipo(Bytes) is null)
                throw new InvalidOperationException("Por ahora solo se aceptan fotos o escaneos en JPG, PNG o WEBP");

            // Que SkiaSharp lo pueda abrir: descarta archivos corruptos o disfrazados
            using (var Prueba = SKBitmap.Decode(Bytes))
            {
                if (Prueba is null) throw new InvalidOperationException("No se pudo leer la imagen");
            }

            var Nombre = $"{Guid.NewGuid():N}.bin";
            await File.WriteAllBytesAsync(Path.Combine(Carpeta, Nombre), Bytes);
            return Nombre;
        }

        public void Eliminar(string Nombre)
        {
            var Ruta = RutaSegura(Nombre);
            if (Ruta is not null && File.Exists(Ruta)) File.Delete(Ruta);
        }

        // Genera la copia para mostrar: JPEG con la marca de agua y los datos de quien la ve
        public byte[]? CopiaConMarca(string Nombre, string Visor)
        {
            var Ruta = RutaSegura(Nombre);
            if (Ruta is null || !File.Exists(Ruta)) return null;

            using var Original = SKBitmap.Decode(Ruta);
            if (Original is null) return null;

            var Escala = Math.Min(1f, LadoMaximo / (float)Math.Max(Original.Width, Original.Height));
            var Ancho = Math.Max(1, (int)(Original.Width * Escala));
            var Alto = Math.Max(1, (int)(Original.Height * Escala));

            using var Superficie = SKSurface.Create(new SKImageInfo(Ancho, Alto));
            var Lienzo = Superficie.Canvas;
            Lienzo.Clear(SKColors.White);
            using (var Imagen = SKImage.FromBitmap(Original))
            {
                Lienzo.DrawImage(Imagen, new SKRect(0, 0, Ancho, Alto), new SKSamplingOptions(SKFilterMode.Linear, SKMipmapMode.Linear));
            }

            DibujarMarca(Lienzo, Ancho, Alto, $"Visto por {Visor} · {DateTime.Now:dd/MM/yyyy HH:mm}");

            using var Final = Superficie.Snapshot();
            using var Datos = Final.Encode(SKEncodedImageFormat.Jpeg, 82);
            return Datos.ToArray();
        }

        private void DibujarMarca(SKCanvas Lienzo, int Ancho, int Alto, string Detalle)
        {
            var Tamano = Math.Max(14f, Math.Min(Ancho, Alto) / 22f);
            using var Letra = new SKFont(Fuente, Tamano);
            using var LetraChica = new SKFont(Fuente, Tamano * 0.6f);
            using var Tinta = new SKPaint { Color = new SKColor(200, 30, 30, 90), IsAntialias = true };
            using var Contorno = new SKPaint { Color = new SKColor(255, 255, 255, 70), IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 2 };

            // Texto en diagonal repetido en toda la hoja: no se puede recortar facilmente
            var Diagonal = (float)Math.Sqrt(Ancho * Ancho + Alto * Alto);
            var Paso = Tamano * 3.2f;
            var AnchoTexto = Letra.MeasureText(TextoMarca) + Tamano * 2;

            Lienzo.Save();
            Lienzo.Translate(Ancho / 2f, Alto / 2f);
            Lienzo.RotateDegrees(-30);
            for (var Y = -Diagonal / 2; Y < Diagonal / 2; Y += Paso)
            {
                var Desfase = ((int)(Y / Paso) % 2) * AnchoTexto / 2;
                for (var X = -Diagonal / 2 - Desfase; X < Diagonal / 2; X += AnchoTexto)
                {
                    Lienzo.DrawText(TextoMarca, X, Y, SKTextAlign.Left, Letra, Contorno);
                    Lienzo.DrawText(TextoMarca, X, Y, SKTextAlign.Left, Letra, Tinta);
                    Lienzo.DrawText(Detalle, X, Y + Tamano * 0.95f, SKTextAlign.Left, LetraChica, Tinta);
                }
            }
            Lienzo.Restore();

            // Franja inferior legible con quien lo vio
            using var Franja = new SKPaint { Color = new SKColor(0, 0, 0, 150) };
            using var Blanco = new SKPaint { Color = SKColors.White, IsAntialias = true };
            var AltoFranja = LetraChica.Size * 2f;
            Lienzo.DrawRect(0, Alto - AltoFranja, Ancho, AltoFranja, Franja);
            Lienzo.DrawText($"Copia sin validez legal · {Detalle}", LetraChica.Size * 0.6f, Alto - AltoFranja * 0.32f, SKTextAlign.Left, LetraChica, Blanco);
        }

        // Evita rutas tipo "..\..\appsettings.json": solo nombres generados por nosotros
        private string? RutaSegura(string Nombre)
        {
            if (!System.Text.RegularExpressions.Regex.IsMatch(Nombre, "^[0-9a-f]{32}\\.bin$")) return null;
            return Path.Combine(Carpeta, Nombre);
        }
    }
}
