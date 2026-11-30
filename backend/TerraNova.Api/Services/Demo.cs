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

        // ===== Mas anunciantes (segunda tanda, idempotente por su propio marcador) =====
        // Para que el catalogo, las consultas y la cola del admin se vean con movimiento. Los avisos
        // copian zona, coordenadas y foto de propiedades ya cargadas del mismo tipo, asi el mapa
        // y las fotos siguen siendo coherentes.
        private const string MarcadorExtra = "marcelo.antelo@demo.terranova.bo";

        private record AnuncianteDemo(string Nombre, string Apellido, string Ci, string Telefono, string? Nit,
            string? Plan, int Avisos, string[] Tipos, bool Alquiler, string Estado, int DiasAlta);

        private static readonly AnuncianteDemo[] Extra =
        [
            new("Marcelo", "Antelo Ribera", "7654321", "71122334", "7654321019", "Profesional", 6, ["Casa", "Departamento"], false, "Verificado", 120),
            new("Carla", "Vaca Díez", "6543217", "72233445", "6543217016", "Inmobiliaria", 7, ["Casa", "Departamento", "Terreno", "Local"], false, "Verificado", 210),
            new("Roberto", "Suárez Peña", "5432176", "73344556", null, null, 1, ["Casa"], false, "Verificado", 30),
            new("Gabriela", "Justiniano Roca", "4321765", "74455667", null, "Profesional", 4, ["Departamento"], true, "Verificado", 75),
            new("Andrés", "Paz Gutiérrez", "3217654", "75566778", "3217654011", "Profesional", 3, ["Terreno"], false, "Verificado", 55),
            new("Valeria", "Rojas Céspedes", "2176543", "76677889", null, "Profesional", 2, ["Departamento"], true, "Pendiente", 3),
            new("Luis", "Fernández Toledo", "1765432", "77788990", null, null, 1, ["Casa"], false, "Observado", 6),
        ];

        private static readonly string[] Interesados =
        [
            "Mariela Rojas", "Diego Áñez", "Paola Saucedo", "Fernando Ortiz", "Lucía Melgar", "Jorge Chávez", "Natalia Pinto",
            "Óscar Montaño", "Silvia Aguilera", "Ricardo Barba", "Daniela Moreno", "Hugo Arteaga", "Camila Soliz", "Iván Peña"
        ];

        private static readonly string[] Mensajes =
        [
            "¿Sigue disponible? Me interesa.", "¿Aceptan crédito hipotecario?", "¿El precio es negociable?",
            "¿Tiene expensas? ¿Cuánto?", "Quisiera más fotos del interior.", "¿Admiten mascotas?",
            "¿Los papeles están al día?", "Busco algo para mudarme el próximo mes."
        ];

        public static async Task<bool> GenerarMasAnunciantes(TerraNovaDbContext Contexto, ServicioDocumentos Documentos)
        {
            if (await Contexto.Trabajadores.AnyAsync(T => T.Email == MarcadorExtra))
                return false;

            var Azar = new Random(2027);
            var Hoy = DateTime.Now;
            var Planes = await Contexto.Planes.ToDictionaryAsync(P => P.Nombre);
            var Plantillas = await Contexto.Propiedades.AsNoTracking()
                .Where(P => P.ImagenUrl != null && P.ImagenUrl.StartsWith("https://") && P.Latitud != null)
                .ToListAsync();
            if (Plantillas.Count == 0) return false;
            var Hash = BCrypt.Net.BCrypt.HashPassword(ClaveAnunciantes);
            var Factura = 2;

            foreach (var D in Extra)
            {
                var Email = $"{Normalizar(D.Nombre)}.{Normalizar(D.Apellido.Split(' ')[0])}@demo.terranova.bo";
                var A = NuevoAnunciante(D.Nombre, D.Apellido, D.Ci, D.Telefono, Email, Hoy.AddDays(-D.DiasAlta));
                A.Nit = D.Nit;
                A.Verificado = D.Estado == "Verificado";
                A.FechaVerificacion = A.Verificado ? Hoy.AddDays(-D.DiasAlta + 4) : null;
                A.ObservacionVerificacion = D.Estado == "Observado" ? "La foto del CI está borrosa: vuelva a subirla con buena luz." : null;
                Contexto.Usuarios.Add(new Usuario
                {
                    NombreUsuario = Normalizar(D.Nombre) + "." + Normalizar(D.Apellido.Split(' ')[0]),
                    ContraseñaHash = Hash, Rol = Permisos.RolAnunciante, Activo = true, IdTrabajadorNavigation = A
                });

                var MaxDestacadas = D.Plan is null ? 0 : Planes[D.Plan].MaxDestacadas;
                var Avisos = new List<Propiedad>();
                for (var I = 0; I < D.Avisos; I++)
                {
                    var Tipo = D.Tipos[I % D.Tipos.Length];
                    var Candidatas = Plantillas.Where(P => P.Tipo == Tipo).ToList();
                    var T = (Candidatas.Count > 0 ? Candidatas : Plantillas)[Azar.Next(Candidatas.Count > 0 ? Candidatas.Count : Plantillas.Count)];
                    var Alquiler = D.Alquiler && Tipo != "Terreno";
                    var Precio = Alquiler
                        ? (decimal)(Math.Round(T.AreaM2 * (28 + Azar.Next(0, 18)) / 10) * 10)
                        : Math.Round(T.Precio * (decimal)(0.85 + Azar.NextDouble() * 0.3) / 1000) * 1000;
                    var Aviso = new Propiedad
                    {
                        Titulo = $"{Tipo} {Adjetivo(Tipo, Azar)} en {T.Zona}", Tipo = Tipo, Direccion = T.Direccion, Zona = T.Zona,
                        Precio = Precio, AreaM2 = T.AreaM2, Habitaciones = T.Habitaciones, Banios = T.Banios, Garajes = T.Garajes,
                        Estado = "Disponible", TipoOperacion = Alquiler ? "Alquiler" : "Venta",
                        Descripcion = $"{Tipo} en {T.Zona}, {T.AreaM2:N0} m². Publicado por su {(D.Plan is null ? "dueño" : "agente")}: trato directo, sin comisión de la plataforma.",
                        ImagenUrl = T.ImagenUrl,
                        Latitud = Math.Round(T.Latitud!.Value + (Azar.NextDouble() - 0.5) * 0.006, 6),
                        Longitud = Math.Round(T.Longitud!.Value + (Azar.NextDouble() - 0.5) * 0.006, 6),
                        FechaPublicacion = Hoy.AddDays(-Azar.Next(1, Math.Max(2, D.DiasAlta - 5))).AddHours(Azar.Next(8, 19)),
                        Destacada = I < MaxDestacadas && I < 2
                    };
                    A.Propiedades.Add(Aviso);
                    Avisos.Add(Aviso);
                }

                if (D.Plan is not null)
                {
                    var Plan = Planes[D.Plan];
                    var Activa = D.Estado == "Verificado";
                    Contexto.Suscripciones.Add(new Suscripcion
                    {
                        IdTrabajadorNavigation = A, IdPlan = Plan.Id, Estado = Activa ? Suscripcion.Activa : Suscripcion.Pendiente,
                        MontoBs = Plan.PrecioMensualBs, MetodoPago = Azar.Next(2) == 0 ? "QR" : "Transferencia",
                        ReferenciaPago = $"DEMO-{Azar.Next(1000, 9999)}", NumeroFactura = Activa ? $"001-DEMO-{Factura++:D4}" : null,
                        FechaSolicitud = Hoy.AddDays(Activa ? -Azar.Next(3, 20) : -1),
                        FechaInicio = Activa ? Hoy.AddDays(-Azar.Next(1, 15)) : null,
                        FechaFin = Activa ? Hoy.AddDays(Azar.Next(10, 29)) : null
                    });
                }
                await Contexto.SaveChangesAsync();

                // Documentos y pasos segun el estado de la cuenta
                var Alta = Hoy.AddDays(-D.DiasAlta);
                var EstadoCi = D.Estado == "Verificado" ? Documento.Aprobado : D.Estado == "Observado" ? Documento.Rechazado : Documento.Pendiente;
                await AgregarDocumento(Contexto, Documentos, A.Id, null, Documento.TipoCiAnverso, EstadoCi, "CI anverso", Alta.AddDays(1),
                    EstadoCi == Documento.Rechazado ? "Foto borrosa, no se leen los datos" : null);
                await AgregarDocumento(Contexto, Documentos, A.Id, null, Documento.TipoCiReverso,
                    EstadoCi == Documento.Rechazado ? Documento.Pendiente : EstadoCi, "CI reverso", Alta.AddDays(1));
                await AgregarDocumento(Contexto, Documentos, A.Id, Avisos[0].Id, Documento.TipoFolioReal,
                    D.Estado == "Verificado" ? Documento.Aprobado : Documento.Pendiente, "Folio real", Alta.AddDays(2));
                Evento(Contexto, A.Id, "Cuenta creada", "Registro público con aceptación de términos", Alta, Normalizar(D.Nombre) + "." + Normalizar(D.Apellido.Split(' ')[0]));
                if (D.Estado == "Verificado")
                {
                    Contexto.VerificacionPasos.Add(new VerificacionPaso
                    {
                        IdTrabajador = A.Id, Codigo = ServicioVerificacion.Contacto, Estado = ServicioVerificacion.Cumplido,
                        Nota = "Confirmado por llamada", RevisadoPor = UsuarioAdmin, Fecha = Alta.AddDays(3)
                    });
                    if (D.Nit is not null)
                        Contexto.VerificacionPasos.Add(new VerificacionPaso
                        {
                            IdTrabajador = A.Id, Codigo = ServicioVerificacion.Nit, Estado = ServicioVerificacion.Cumplido,
                            Nota = "Padrón del SIN: activo y a su nombre", RevisadoPor = UsuarioAdmin, Fecha = Alta.AddDays(3)
                        });
                    Evento(Contexto, A.Id, "Cuenta verificada", "Todos los pasos cumplidos", Alta.AddDays(4), UsuarioAdmin);
                }
                else if (D.Estado == "Observado")
                    Evento(Contexto, A.Id, "Cuenta observada", "La foto del CI está borrosa", Alta.AddDays(2), UsuarioAdmin);

                // Consultas recibidas (solo los avisos publicos reciben)
                if (A.Verificado)
                    foreach (var Aviso in Avisos)
                        for (var K = Azar.Next(0, 4); K > 0; K--)
                        {
                            var Visita = Azar.Next(3) == 0;
                            var Fecha = Hoy.AddDays(-Azar.Next(0, 20)).AddHours(-Azar.Next(0, 10));
                            Contexto.Consultas.Add(Consulta(Aviso.Id, Visita ? "Visita" : "Consulta", Interesados[Azar.Next(Interesados.Length)],
                                $"7{Azar.Next(0, 10_000_000):D7}", Mensajes[Azar.Next(Mensajes.Length)],
                                Visita ? Hoy.AddDays(Azar.Next(1, 8)).Date.AddHours(Azar.Next(9, 18)) : null,
                                Fecha < Hoy.AddDays(-7) ? "Atendida" : "Nueva", Fecha));
                        }
                await Contexto.SaveChangesAsync();
            }
            return true;
        }

        private static string Adjetivo(string Tipo, Random Azar)
        {
            string[] Opciones = Tipo switch
            {
                "Casa" => ["familiar", "con patio", "de dos plantas", "remodelada", "con piscina", "en condominio"],
                "Departamento" => ["luminoso", "amoblado", "a estrenar", "con balcón", "céntrico"],
                "Terreno" => ["esquina", "con servicios", "para inversión", "plano"],
                _ => ["sobre avenida", "en zona comercial", "con vitrina"],
            };
            return Opciones[Azar.Next(Opciones.Length)];
        }

        private static string Normalizar(string Texto) =>
            new string(Texto.ToLowerInvariant().Normalize(System.Text.NormalizationForm.FormD)
                .Where(C => System.Globalization.CharUnicodeInfo.GetUnicodeCategory(C) != System.Globalization.UnicodeCategory.NonSpacingMark)
                .ToArray());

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
            int? IdPropiedad, string Tipo, string Estado, string Titulo, DateTime Fecha, string? Observacion = null)
        {
            var Bytes = ImagenDocumento(Titulo);
            var Aprobado = Estado == Documento.Aprobado;
            Contexto.Documentos.Add(new Documento
            {
                IdTrabajador = IdTrabajador, IdPropiedad = IdPropiedad, Tipo = Tipo,
                Archivo = await Documentos.GuardarBytes(Bytes), NombreOriginal = $"{Titulo.ToLowerInvariant().Replace(' ', '-')}.png",
                TamanoBytes = Bytes.Length, Estado = Estado, FechaSubida = Fecha, Observacion = Observacion,
                FechaRevision = Estado == Documento.Pendiente ? null : Fecha.AddDays(1),
                RevisadoPor = Estado == Documento.Pendiente ? null : UsuarioAdmin,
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
