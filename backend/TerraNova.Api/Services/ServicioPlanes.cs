using System.ComponentModel.DataAnnotations;
using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using TerraNova.Api.Models;
using TerraNova.Shared;

namespace TerraNova.Api.Services
{
    // Reglas del modelo de negocio (suscripcion / publicacion paga):
    // - Sin suscripcion activa, el anunciante tiene el plan gratuito (el mas barato).
    // - Publicaciones activas (Disponible/Reservada) <= MaxPublicaciones del plan vigente.
    // - Destacadas <= MaxDestacadas.
    public class ServicioPlanes
    {
        public static readonly string[] EstadosActivos = ["Disponible", "Reservada"];

        private readonly TerraNovaDbContext Contexto;

        public ServicioPlanes(TerraNovaDbContext contexto) => Contexto = contexto;

        // Una propiedad aparece en el catalogo publico si esta activa y su anunciante es de la
        // inmobiliaria o es un anunciante VERIFICADO y activo.
        public static readonly Expression<Func<Propiedad, bool>> VisibleEnCatalogo = p =>
            EstadosActivos.Contains(p.Estado)
            && p.IdTrabajadorNavigation.Activo
            && (p.IdTrabajadorNavigation.Cargo != Permisos.CargoAnunciante || p.IdTrabajadorNavigation.Verificado);

        public async Task<(Plan Plan, DateTime? Vence)> PlanVigente(int IdTrabajador)
        {
            var Ahora = DateTime.Now;
            var Activa = await Contexto.Suscripciones
                .Include(s => s.IdPlanNavigation)
                .Where(s => s.IdTrabajador == IdTrabajador && s.Estado == Suscripcion.Activa && s.FechaFin >= Ahora)
                .OrderByDescending(s => s.FechaFin)
                .FirstOrDefaultAsync();
            if (Activa is not null) return (Activa.IdPlanNavigation, Activa.FechaFin);

            var Gratis = await Contexto.Planes.Where(p => p.Activo).OrderBy(p => p.PrecioMensualBs).FirstAsync();
            return (Gratis, null);
        }

        public async Task<(int Publicaciones, int Destacadas)> Uso(int IdTrabajador, int? ExcluirPropiedad = null)
        {
            var Activas = Contexto.Propiedades.Where(p =>
                p.IdTrabajador == IdTrabajador && EstadosActivos.Contains(p.Estado) && p.Id != ExcluirPropiedad);
            return (await Activas.CountAsync(), await Activas.CountAsync(p => p.Destacada));
        }

        // Devuelve el mensaje de error si el anuncio supera el plan, o null si se puede guardar
        public async Task<string?> ValidarLimites(int IdTrabajador, AnuncioDTO Anuncio)
        {
            if (!EstadosActivos.Contains(Anuncio.Estado)) return null;

            var (Plan, _) = await PlanVigente(IdTrabajador);
            var (Publicaciones, Destacadas) = await Uso(IdTrabajador, Anuncio.Id == 0 ? null : Anuncio.Id);

            if (Publicaciones + 1 > Plan.MaxPublicaciones)
                return $"Su plan {Plan.Nombre} permite {Plan.MaxPublicaciones} publicaciones activas. Retire una o mejore su plan.";
            if (Anuncio.Destacada && Destacadas + 1 > Plan.MaxDestacadas)
                return Plan.MaxDestacadas == 0
                    ? $"Su plan {Plan.Nombre} no incluye propiedades destacadas."
                    : $"Su plan {Plan.Nombre} permite {Plan.MaxDestacadas} destacadas.";
            return null;
        }

        public static PlanDTO ADto(Plan p) => new()
        {
            Id = p.Id,
            Nombre = p.Nombre,
            Descripcion = p.Descripcion,
            PrecioMensualBs = p.PrecioMensualBs,
            MaxPublicaciones = p.MaxPublicaciones,
            MaxDestacadas = p.MaxDestacadas
        };
    }

    public static class Validacion
    {
        // Valida las DataAnnotations del DTO (la API tiene desactivada la validacion automatica)
        public static string? PrimerError(object Datos)
        {
            var Errores = new List<ValidationResult>();
            return Validator.TryValidateObject(Datos, new ValidationContext(Datos), Errores, validateAllProperties: true)
                ? null
                : Errores[0].ErrorMessage ?? "Datos inválidos";
        }
    }
}
