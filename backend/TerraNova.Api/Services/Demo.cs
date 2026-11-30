using Microsoft.EntityFrameworkCore;
using SkiaSharp;
using TerraNova.Api.Models;

namespace TerraNova.Api.Services
{
    // Demo publica del portafolio (Demo:Habilitado = true):
    //   - datos del marketplace: un anunciante verificado con plan y avisos, y otro pendiente de revision;
    //   - entrada con un clic para cada rol (DemoController);
    //   - un guardia que bloquea lo que romperia la demo para el siguiente visitante.
    public static class Demo
    {
        public const string UsuarioAnunciante = "sofia";
        public const string UsuarioAgente = "lucia";
        public const string UsuarioAdmin = "admin";
        private const string EmailAnunciante = "sofia.rojas@demo.terranova.bo";
        private const string EmailPendiente = "diego.mendez@demo.terranova.bo";
        private const string ClaveAnunciantes = "Anunciante123!";

        // Rol pedido en el boton -> usuario de la demo
        public static readonly IReadOnlyDictionary<string, string> UsuarioPorRol = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            [Permisos.RolAnunciante] = UsuarioAnunciante,
            ["Agente"] = UsuarioAgente,
            ["Admin"] = UsuarioAdmin,
        };

        // "true"/"false"; cualquier otro valor deja la demo apagada en vez de romper cada peticion
        public static bool Habilitada(IConfiguration Config) =>
            bool.TryParse(Config["Demo:Habilitado"], out var Valor) && Valor;

        // ===== Datos =====
        // Idempotente: si el anunciante de la demo ya existe, no hace nada.
        public static async Task<bool> GenerarMarketplace(TerraNovaDbContext Contexto, ServicioDocumentos Documentos)
        {
            if (await Contexto.Usuarios.AnyAsync(U => U.NombreUsuario == UsuarioAnunciante))
                return false;

            var Hoy = DateTime.Now;
            var Fotos = await Contexto.Propiedades
                .Where(P => P.ImagenUrl != null && P.ImagenUrl.StartsWith("https://"))
                .Select(P => P.ImagenUrl!).Distinct().Take(12).ToListAsync();
            string Foto(int I) => Fotos.Count == 0 ? "" : Fotos[I % Fotos.Count];
            var Hash = BCrypt.Net.BCrypt.HashPassword(ClaveAnunciantes);
            var Profesional = await Contexto.Planes.FirstAsync(P => P.Nombre == "Profesional");

            // ----- Anunciante verificado: plan Profesional activo, 4 avisos, consultas -----
            var Sofia = NuevoAnunciante("Sofía", "Rojas Vaca", "9876543", "76543210", EmailAnunciante, Hoy.AddDays(-40));
            Sofia.Verificado = true;
            Sofia.FechaVerificacion = Hoy.AddDays(-35);
            Contexto.Usuarios.Add(new Usuario
            {
                NombreUsuario = UsuarioAnunciante, ContraseñaHash = Hash, Rol = Permisos.RolAnunciante,
                Activo = true, IdTrabajadorNavigation = Sofia
            });

            var Avisos = new[]
            {
                Aviso("Casa con jardín en Equipetrol Norte", "Casa", "Equipetrol", 185000, 320, 4, 3, 2, "Venta", -17.7635, -63.1962, Foto(0), Hoy.AddDays(-30)),
                Aviso("Departamento amoblado cerca del Cristo", "Departamento", "Centro", 3800, 95, 2, 2, 1, "Alquiler", -17.7756, -63.1950, Foto(1), Hoy.AddDays(-21)),
                Aviso("Terreno esquina en Urubó", "Terreno", "Urubó", 62000, 600, 0, 0, 0, "Venta", -17.7720, -63.2410, Foto(2), Hoy.AddDays(-12)),
                Aviso("Casa de dos plantas en Las Palmas", "Casa", "Las Palmas", 240000, 410, 5, 4, 2, "Venta", -17.8030, -63.2030, Foto(3), Hoy.AddDays(-5)),
            };
            Avisos[0].Destacada = true;
            foreach (var A in Avisos) Sofia.Propiedades.Add(A);
            Contexto.Suscripciones.Add(new Suscripcion
            {
                IdTrabajadorNavigation = Sofia, IdPlan = Profesional.Id, Estado = Suscripcion.Activa,
                MontoBs = Profesional.PrecioMensualBs, MetodoPago = "QR", ReferenciaPago = "QR-DEMO-0001",
                NumeroFactura = "001-DEMO-0001", FechaSolicitud = Hoy.AddDays(-36),
                FechaInicio = Hoy.AddDays(-5), FechaFin = Hoy.AddDays(25)
            });
            await Contexto.SaveChangesAsync();

            Contexto.Consultas.AddRange(
                Consulta(Avisos[0].Id, "Consulta", "Mariana Céspedes", "71234567", "¿Aceptan crédito hipotecario? Me interesa la casa.", null, "Nueva", Hoy.AddHours(-6)),
                Consulta(Avisos[1].Id, "Visita", "Jorge Añez", "69876543", "Quisiera verlo esta semana por la tarde.", Hoy.AddDays(3).Date.AddHours(17), "Nueva", Hoy.AddDays(-1)),
                Consulta(Avisos[3].Id, "Consulta", "Paola Justiniano", "77012345", "¿El precio es negociable?", null, "Atendida", Hoy.AddDays(-4)));

            // Documentos aprobados (imagenes generadas, privadas con marca de agua como las reales)
            await AgregarDocumento(Contexto, Documentos, Sofia.Id, null, Documento.TipoCiAnverso, Documento.Aprobado, "CI anverso", Hoy.AddDays(-38));
            await AgregarDocumento(Contexto, Documentos, Sofia.Id, null, Documento.TipoCiReverso, Documento.Aprobado, "CI reverso", Hoy.AddDays(-38));
            await AgregarDocumento(Contexto, Documentos, Sofia.Id, Avisos[0].Id, Documento.TipoFolioReal, Documento.Aprobado, "Folio real", Hoy.AddDays(-37));
            Contexto.VerificacionPasos.Add(new VerificacionPaso
            {
                IdTrabajador = Sofia.Id, Codigo = ServicioVerificacion.Contacto, Estado = ServicioVerificacion.Cumplido,
                Nota = "Confirmado por WhatsApp", RevisadoPor = UsuarioAdmin, Fecha = Hoy.AddDays(-36)
            });
            Evento(Contexto, Sofia.Id, "Cuenta creada", "Registro público con aceptación de términos", Hoy.AddDays(-40), UsuarioAnunciante);
            Evento(Contexto, Sofia.Id, "Documentos aprobados", "CI anverso, CI reverso y folio real", Hoy.AddDays(-37), UsuarioAdmin);
            Evento(Contexto, Sofia.Id, "Cuenta verificada", "Todos los pasos cumplidos", Hoy.AddDays(-35), UsuarioAdmin);
            Evento(Contexto, Sofia.Id, "Pago aprobado", "Plan Profesional, factura 001-DEMO-0001", Hoy.AddDays(-5), UsuarioAdmin);

            // ----- Anunciante pendiente: lo que el admin tiene para revisar -----
            var Diego = NuevoAnunciante("Diego", "Méndez Suárez", "8765432", "70011223", EmailPendiente, Hoy.AddDays(-2));
            Diego.Nit = "8765432015";
            Contexto.Usuarios.Add(new Usuario
            {
                NombreUsuario = "diego", ContraseñaHash = Hash, Rol = Permisos.RolAnunciante, Activo = true, IdTrabajadorNavigation = Diego
            });
            var AvisoDiego = Aviso("Monoambiente a estrenar en Sirari", "Departamento", "Sirari", 2900, 48, 1, 1, 0, "Alquiler", -17.7600, -63.1990, Foto(4), Hoy.AddDays(-1));
            Diego.Propiedades.Add(AvisoDiego);
            Contexto.Suscripciones.Add(new Suscripcion
            {
                IdTrabajadorNavigation = Diego, IdPlan = Profesional.Id, Estado = Suscripcion.Pendiente,
                MontoBs = Profesional.PrecioMensualBs, MetodoPago = "Transferencia", ReferenciaPago = "TRF-DEMO-0042",
                FechaSolicitud = Hoy.AddHours(-20)
            });
            await Contexto.SaveChangesAsync();
            await AgregarDocumento(Contexto, Documentos, Diego.Id, null, Documento.TipoCiAnverso, Documento.Pendiente, "CI anverso", Hoy.AddDays(-1));
            await AgregarDocumento(Contexto, Documentos, Diego.Id, null, Documento.TipoCiReverso, Documento.Pendiente, "CI reverso", Hoy.AddDays(-1));
            await AgregarDocumento(Contexto, Documentos, Diego.Id, AvisoDiego.Id, Documento.TipoFolioReal, Documento.Pendiente, "Folio real", Hoy.AddDays(-1));
            Evento(Contexto, Diego.Id, "Cuenta creada", "Registro público con aceptación de términos", Hoy.AddDays(-2), "diego");
            await Contexto.SaveChangesAsync();
            return true;
        }

        private static Trabajador NuevoAnunciante(string Nombre, string Apellido, string Ci, string Telefono, string Email, DateTime Alta) => new()
        {
            Nombre = Nombre, Apellido = Apellido, Ci = Ci, Telefono = Telefono, Email = Email,
            Cargo = Permisos.CargoAnunciante, PorcentajeComision = 0,
            FechaContratacion = DateOnly.FromDateTime(Alta), Activo = true, Verificado = false
        };

        private static Propiedad Aviso(string Titulo, string Tipo, string Zona, decimal Precio, double Area, int Hab, int Ban, int Gar,
            string Operacion, double Lat, double Lng, string Foto, DateTime Publicada) => new()
        {
            Titulo = Titulo, Tipo = Tipo, Direccion = $"Zona {Zona}", Zona = Zona, Precio = Precio, AreaM2 = Area,
            Habitaciones = Hab, Banios = Ban, Garajes = Gar, Estado = "Disponible", TipoOperacion = Operacion,
            Descripcion = $"{Titulo}. Aviso de demostración publicado por un anunciante verificado.",
            ImagenUrl = Foto, Latitud = Lat, Longitud = Lng, FechaPublicacion = Publicada
        };

        private static Consulta Consulta(int IdPropiedad, string Tipo, string Nombre, string Telefono, string Mensaje,
            DateTime? Preferida, string Estado, DateTime Fecha) => new()
        {
            IdPropiedad = IdPropiedad, Tipo = Tipo, Nombre = Nombre, Telefono = Telefono, Mensaje = Mensaje,
            FechaPreferida = Preferida, AceptaPrivacidad = true, Estado = Estado, FechaCreacion = Fecha
        };

        private static void Evento(TerraNovaDbContext Contexto, int IdTrabajador, string Accion, string Detalle, DateTime Fecha, string Usuario) =>
            Contexto.VerificacionEventos.Add(new VerificacionEvento
            {
                IdTrabajador = IdTrabajador, Accion = Accion, Detalle = Detalle, Usuario = Usuario, Fecha = Fecha
            });

        private static async Task AgregarDocumento(TerraNovaDbContext Contexto, ServicioDocumentos Documentos, int? IdTrabajador,
            int? IdPropiedad, string Tipo, string Estado, string Titulo, DateTime Fecha)
        {
            var Bytes = ImagenDocumento(Titulo);
            var Aprobado = Estado == Documento.Aprobado;
            Contexto.Documentos.Add(new Documento
            {
                IdTrabajador = IdTrabajador, IdPropiedad = IdPropiedad, Tipo = Tipo,
                Archivo = await Documentos.GuardarBytes(Bytes), NombreOriginal = $"{Titulo.ToLowerInvariant().Replace(' ', '-')}.png",
                TamanoBytes = Bytes.Length, Estado = Estado, FechaSubida = Fecha,
                FechaRevision = Aprobado ? Fecha.AddDays(1) : null,
                RevisadoPor = Aprobado ? UsuarioAdmin : null,
                ChecksCumplidos = Aprobado && ServicioVerificacion.Checklists.TryGetValue(Tipo, out var Items)
                    ? string.Join(",", Items.Select(I => I.Codigo)) : null
            });
        }

        // Imagen de ejemplo en lugar de un documento real
        private static byte[] ImagenDocumento(string Titulo)
        {
            using var Superficie = SKSurface.Create(new SKImageInfo(900, 560));
            var Lienzo = Superficie.Canvas;
            Lienzo.Clear(new SKColor(0xF4, 0xF1, 0xEA));
            using var Borde = new SKPaint { Color = new SKColor(0x2F, 0x5D, 0x50), Style = SKPaintStyle.Stroke, StrokeWidth = 8, IsAntialias = true };
            Lienzo.DrawRoundRect(new SKRect(20, 20, 880, 540), 24, 24, Borde);
            using var Grande = new SKFont(SKTypeface.Default, 54);
            using var Chica = new SKFont(SKTypeface.Default, 30);
            using var Tinta = new SKPaint { Color = new SKColor(0x22, 0x2B, 0x28), IsAntialias = true };
            Lienzo.DrawText(Titulo.ToUpperInvariant(), 60, 200, SKTextAlign.Left, Grande, Tinta);
            Lienzo.DrawText("Documento de demostración", 60, 280, SKTextAlign.Left, Chica, Tinta);
            Lienzo.DrawText("No corresponde a ninguna persona real", 60, 330, SKTextAlign.Left, Chica, Tinta);
            using var Imagen = Superficie.Snapshot();
            using var Datos = Imagen.Encode(SKEncodedImageFormat.Png, 90);
            return Datos.ToArray();
        }

        // ===== Guardia =====
        // Con la demo habilitada, bloquea lo que dejaria la demo rota para el siguiente visitante.
        public static IApplicationBuilder UsarGuardiaDemo(this IApplicationBuilder App) => App.Use(async (Http, Siguiente) =>
        {
            var Config = Http.RequestServices.GetRequiredService<IConfiguration>();
            if (Habilitada(Config) && await Bloquear(Http))
            {
                Http.Response.StatusCode = StatusCodes.Status403Forbidden;
                await Http.Response.WriteAsJsonAsync(new { esCorrecto = false, mensaje = "Desactivado en la demo pública." });
                return;
            }
            await Siguiente();
        });

        private static async Task<bool> Bloquear(HttpContext Http)
        {
            var Metodo = Http.Request.Method;
            if (!HttpMethods.IsPut(Metodo) && !HttpMethods.IsDelete(Metodo)) return false;
            var Ruta = (Http.Request.Path.Value ?? "").TrimEnd('/').ToLowerInvariant();

            // Usuarios: cambiar clave/rol o borrar cuentas (incluidas las de los botones)
            if (HttpMethods.IsDelete(Metodo) && (Ruta.StartsWith("/api/usuario/eliminar/") || Ruta.StartsWith("/api/trabajador/eliminar/")))
                return true;
            if (HttpMethods.IsPut(Metodo) && (Ruta.StartsWith("/api/usuario/modificar/") || Ruta == "/api/cuenta/perfil"))
                return true;

            // Acciones sobre las cuentas de los botones o sobre los avisos y documentos del anunciante demo
            var Id = UltimoNumero(Ruta);
            if (Id is null) return false;
            var Contexto = Http.RequestServices.GetRequiredService<TerraNovaDbContext>();
            var Cuentas = await Contexto.Usuarios
                .Where(U => U.IdTrabajador != null && UsuarioPorRol.Values.Contains(U.NombreUsuario))
                .Select(U => U.IdTrabajador!.Value).ToListAsync();

            if (HttpMethods.IsPut(Metodo) && (Ruta.StartsWith("/api/trabajador/modificar/")
                || Ruta.StartsWith("/api/admin/anunciantes/") && Ruta.EndsWith("/suspender")
                || Ruta.StartsWith("/api/verificacion/observar/")))
                return Cuentas.Contains(Id.Value);

            if (HttpMethods.IsPut(Metodo) && (Ruta.StartsWith("/api/admin/propiedades/") && Ruta.EndsWith("/retirar")
                || Ruta.StartsWith("/api/anuncio/retirar/")))
                return await Contexto.Propiedades.AnyAsync(P => P.Id == Id && Cuentas.Contains(P.IdTrabajador));

            if (HttpMethods.IsPut(Metodo) && Ruta.StartsWith("/api/documento/rechazar/")
                || HttpMethods.IsDelete(Metodo) && Ruta.StartsWith("/api/documento/"))
                return await Contexto.Documentos.AnyAsync(D => D.Id == Id && (D.IdTrabajador != null && Cuentas.Contains(D.IdTrabajador.Value)
                    || D.IdPropiedad != null && Cuentas.Contains(D.IdPropiedadNavigation!.IdTrabajador)));
            return false;
        }

        private static int? UltimoNumero(string Ruta) =>
            Ruta.Split('/').Select(P => int.TryParse(P, out var N) ? N : (int?)null).LastOrDefault(N => N is not null);
    }
}
