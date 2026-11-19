using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TerraNova.Api.Models;
using TerraNova.Api.Services;
using TerraNova.Shared;

namespace TerraNova.Api.Controllers;

// Administracion del marketplace: metricas, anunciantes, suspension y moderacion de avisos.
[Route("api/[controller]")]
[ApiController]
[Authorize(Roles = Permisos.RolAdmin)]
public class AdminController : ControllerBase
{
    private readonly TerraNovaDbContext Contexto;
    private readonly ServicioVerificacion Verificacion;

    public AdminController(TerraNovaDbContext contexto, ServicioVerificacion verificacion)
    {
        Contexto = contexto;
        Verificacion = verificacion;
    }

    private string Usuario => User.FindFirstValue(ClaimTypes.Name) ?? "admin";

    private IQueryable<Trabajador> Anunciantes => Contexto.Trabajadores.Where(t => t.Cargo == Permisos.CargoAnunciante);

    [HttpGet("Resumen")]
    public async Task<IActionResult> Resumen()
    {
        var Ahora = DateTime.Now;
        var InicioMes = new DateTime(Ahora.Year, Ahora.Month, 1);
        var Activas = Contexto.Propiedades.Where(p => ServicioPlanes.EstadosActivos.Contains(p.Estado));

        var Resumen = new AdminResumenDTO
        {
            Anunciantes = await Anunciantes.CountAsync(),
            AnunciantesPendientes = await Anunciantes.CountAsync(t => t.Activo && !t.Verificado),
            AnunciantesSuspendidos = await Anunciantes.CountAsync(t => !t.Activo),
            PropiedadesPublicadas = await Contexto.Propiedades.CountAsync(ServicioPlanes.VisibleEnCatalogo),
            PropiedadesOcultas = await Activas.CountAsync(p => p.IdTrabajadorNavigation.Cargo == Permisos.CargoAnunciante
                && (!p.IdTrabajadorNavigation.Verificado || !p.IdTrabajadorNavigation.Activo)),
            DocumentosPendientes = await Contexto.Documentos.CountAsync(d => d.Estado == Documento.Pendiente),
            PagosPendientes = await Contexto.Suscripciones.CountAsync(s => s.Estado == Suscripcion.Pendiente),
            // Ingresos = pagos aprobados este mes (FechaInicio = fecha de aprobacion)
            IngresosMesBs = await Contexto.Suscripciones
                .Where(s => s.FechaInicio >= InicioMes && (s.Estado == Suscripcion.Activa || s.Estado == Suscripcion.Reemplazada))
                .SumAsync(s => (decimal?)s.MontoBs) ?? 0,
            SuscripcionesActivas = await Contexto.Suscripciones.CountAsync(s => s.Estado == Suscripcion.Activa && s.FechaFin >= Ahora),
            ConsultasMes = await Contexto.Consultas.CountAsync(c => c.FechaCreacion >= InicioMes)
        };
        return Ok(new ResponseAPI<AdminResumenDTO> { EsCorrecto = true, Valor = Resumen });
    }

    // GET api/Admin/Anunciantes?buscar=ana&estado=Pendiente|Verificado|Suspendido
    [HttpGet("Anunciantes")]
    public async Task<IActionResult> ListaAnunciantes(string? buscar, string? estado)
    {
        var Consulta = Anunciantes;
        if (!string.IsNullOrWhiteSpace(buscar))
        {
            var Texto = buscar.Trim();
            Consulta = Consulta.Where(t => (t.Nombre + " " + t.Apellido).Contains(Texto) || t.Ci.Contains(Texto)
                || t.Email.Contains(Texto) || (t.Nit != null && t.Nit.Contains(Texto)) || t.Telefono.Contains(Texto));
        }
        Consulta = estado switch
        {
            "Pendiente" => Consulta.Where(t => t.Activo && !t.Verificado),
            "Verificado" => Consulta.Where(t => t.Activo && t.Verificado),
            "Suspendido" => Consulta.Where(t => !t.Activo),
            _ => Consulta
        };

        var Lista = await ProyectarResumen(Consulta.OrderByDescending(t => t.Id)).ToListAsync();
        return Ok(new ResponseAPI<List<AnuncianteResumenDTO>> { EsCorrecto = true, Valor = Lista });
    }

    [HttpGet("Anunciantes/{id:int}")]
    public async Task<IActionResult> DetalleAnunciante(int id)
    {
        var Resumen = await ProyectarResumen(Anunciantes.Where(t => t.Id == id)).FirstOrDefaultAsync();
        if (Resumen is null) return NotFound(Fallo("Anunciante no encontrado"));

        var Extra = await Anunciantes.Where(t => t.Id == id)
            .Select(t => new { t.ObservacionVerificacion, t.MotivoSuspension }).FirstAsync();

        var Detalle = new AnuncianteDetalleDTO
        {
            IdTrabajador = Resumen.IdTrabajador,
            NombreCompleto = Resumen.NombreCompleto,
            Ci = Resumen.Ci,
            Nit = Resumen.Nit,
            Telefono = Resumen.Telefono,
            Email = Resumen.Email,
            Verificado = Resumen.Verificado,
            Activo = Resumen.Activo,
            Plan = Resumen.Plan,
            PlanVence = Resumen.PlanVence,
            PropiedadesActivas = Resumen.PropiedadesActivas,
            DocumentosPendientes = Resumen.DocumentosPendientes,
            FechaRegistro = Resumen.FechaRegistro,
            ObservacionVerificacion = Extra.ObservacionVerificacion,
            MotivoSuspension = Extra.MotivoSuspension,
            Propiedades = await AnuncioController.Proyectar(Contexto.Propiedades.Where(p => p.IdTrabajador == id)).ToListAsync(),
            Documentos = await DocumentoController.Proyectar(Contexto.Documentos.Where(d => d.IdTrabajador == id)).ToListAsync(),
            Suscripciones = await SuscripcionController.Proyectar(Contexto.Suscripciones.Where(s => s.IdTrabajador == id)).ToListAsync()
        };
        return Ok(new ResponseAPI<AnuncianteDetalleDTO> { EsCorrecto = true, Valor = Detalle });
    }

    // Suspender: la cuenta no puede entrar ni usar la API (ver UsuarioActivoFiltro) y sus avisos se ocultan
    [HttpPut("Anunciantes/{id:int}/Suspender")]
    public async Task<IActionResult> Suspender(int id, [FromBody] MotivoDTO Datos)
    {
        if (Validacion.PrimerError(Datos) is { } Error) return BadRequest(Fallo(Error));
        return await CambiarActivo(id, false, Datos.Motivo.Trim());
    }

    [HttpPut("Anunciantes/{id:int}/Reactivar")]
    public Task<IActionResult> Reactivar(int id) => CambiarActivo(id, true, null);

    private async Task<IActionResult> CambiarActivo(int Id, bool Activo, string? Motivo)
    {
        var T = await Anunciantes.FirstOrDefaultAsync(t => t.Id == Id);
        if (T is null) return NotFound(Fallo("Anunciante no encontrado"));

        T.Activo = Activo;
        T.MotivoSuspension = Motivo;
        foreach (var U in await Contexto.Usuarios.Where(u => u.IdTrabajador == Id).ToListAsync()) U.Activo = Activo;
        Verificacion.Registrar(Id, Usuario, Activo ? "Cuenta reactivada" : "Cuenta suspendida", Motivo);
        await Contexto.SaveChangesAsync();
        return Ok(new ResponseAPI<int> { EsCorrecto = true, Valor = Id, Mensaje = Activo ? "Cuenta reactivada" : "Cuenta suspendida: sus avisos dejaron de mostrarse" });
    }

    // Moderacion: retirar cualquier aviso (contenido falso, duplicado, sin autorizacion del dueño...)
    [HttpPut("Propiedades/{id:int}/Retirar")]
    public async Task<IActionResult> RetirarPropiedad(int id, [FromBody] MotivoDTO Datos)
    {
        if (Validacion.PrimerError(Datos) is { } Error) return BadRequest(Fallo(Error));
        var P = await Contexto.Propiedades.FirstOrDefaultAsync(p => p.Id == id);
        if (P is null) return NotFound(Fallo("Propiedad no encontrada"));
        P.Estado = "Retirada";
        P.Destacada = false;
        P.MotivoRetiro = Datos.Motivo.Trim();
        Verificacion.Registrar(P.IdTrabajador, Usuario, "Aviso retirado por el administrador", $"{P.Titulo}: {P.MotivoRetiro}");
        await Contexto.SaveChangesAsync();
        return Ok(new ResponseAPI<int> { EsCorrecto = true, Valor = id, Mensaje = "Aviso retirado" });
    }

    private IQueryable<AnuncianteResumenDTO> ProyectarResumen(IQueryable<Trabajador> Origen)
    {
        var Ahora = DateTime.Now;
        return Origen.Select(t => new AnuncianteResumenDTO
        {
            IdTrabajador = t.Id,
            NombreCompleto = t.Nombre + " " + t.Apellido,
            Ci = t.Ci,
            Nit = t.Nit,
            Telefono = t.Telefono,
            Email = t.Email,
            Verificado = t.Verificado,
            Activo = t.Activo,
            Plan = t.Suscripciones
                .Where(s => s.Estado == Suscripcion.Activa && s.FechaFin >= Ahora)
                .OrderByDescending(s => s.FechaFin)
                .Select(s => s.IdPlanNavigation.Nombre)
                .FirstOrDefault() ?? "Particular",
            PlanVence = t.Suscripciones
                .Where(s => s.Estado == Suscripcion.Activa && s.FechaFin >= Ahora)
                .OrderByDescending(s => s.FechaFin)
                .Select(s => s.FechaFin)
                .FirstOrDefault(),
            PropiedadesActivas = t.Propiedades.Count(p => ServicioPlanes.EstadosActivos.Contains(p.Estado)),
            DocumentosPendientes = t.Documentos.Count(d => d.Estado == Documento.Pendiente),
            FechaRegistro = t.FechaContratacion
        });
    }

    private static ResponseAPI<int> Fallo(string Mensaje) => new() { EsCorrecto = false, Mensaje = Mensaje };
}
