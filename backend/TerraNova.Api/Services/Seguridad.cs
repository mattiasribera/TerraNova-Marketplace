using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;

namespace TerraNova.Api.Services
{
    // Configuracion de seguridad del sitio publico: CORS y limite de envios
    public static class Seguridad
    {
        public const string PoliticaCors = "SitioWeb";
        public const string PoliticaConsultas = "Consultas";
        public const string PoliticaRegistro = "Registro";
        public const string PoliticaDemo = "Demo";

        public static IServiceCollection AgregarSeguridadPublica(this IServiceCollection Servicios, IConfiguration Configuracion)
        {
            // Solo el frontend propio puede llamar a la API desde el navegador.
            // En produccion se configura "Frontend:Origenes" con el dominio real.
            var Origenes = Configuracion.GetSection("Frontend:Origenes").Get<string[]>() ?? ["http://localhost:4200"];
            Servicios.AddCors(Opciones => Opciones.AddPolicy(PoliticaCors, Politica =>
                Politica.WithOrigins(Origenes).AllowAnyHeader().AllowAnyMethod()));

            // Maximo 5 consultas cada 10 minutos por IP (anti-spam del formulario publico)
            Servicios.AddRateLimiter(Opciones =>
            {
                Opciones.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
                Opciones.AddPolicy(PoliticaConsultas, Contexto =>
                    RateLimitPartition.GetFixedWindowLimiter(
                        Contexto.Connection.RemoteIpAddress?.ToString() ?? "desconocida",
                        _ => new FixedWindowRateLimiterOptions { PermitLimit = 5, Window = TimeSpan.FromMinutes(10) }));

                // Maximo 5 cuentas nuevas por hora por IP
                Opciones.AddPolicy(PoliticaRegistro, Contexto =>
                    RateLimitPartition.GetFixedWindowLimiter(
                        Contexto.Connection.RemoteIpAddress?.ToString() ?? "desconocida",
                        _ => new FixedWindowRateLimiterOptions { PermitLimit = 5, Window = TimeSpan.FromHours(1) }));

                // Entrada con un clic de la demo publica: 20 por minuto por IP
                Opciones.AddPolicy(PoliticaDemo, Contexto =>
                    RateLimitPartition.GetFixedWindowLimiter(
                        Contexto.Connection.RemoteIpAddress?.ToString() ?? "desconocida",
                        _ => new FixedWindowRateLimiterOptions { PermitLimit = 20, Window = TimeSpan.FromMinutes(1) }));
            });
            return Servicios;
        }
    }
}
