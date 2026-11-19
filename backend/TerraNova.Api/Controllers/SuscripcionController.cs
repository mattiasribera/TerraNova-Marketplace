using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TerraNova.Api.Models;
using TerraNova.Api.Services;
using TerraNova.Shared;

namespace TerraNova.Api.Controllers;

// Cobro de planes SIN pasarela automatica:
// 1. El anunciante paga por QR o transferencia e informa el comprobante (Pendiente).
// 2. El admin confirma el deposito y registra el numero de FACTURA emitida (Activa por 30 dias).
[Route("api/[controller]")]
[ApiController]
[Authorize]
public class SuscripcionController : ControllerBase
{
    private const int DiasPorPeriodo = 30;

    private readonly TerraNovaDbContext Contexto;
    private readonly IConfiguration Config;

    public SuscripcionController(TerraNovaDbContext contexto, IConfiguration config)
    {
        Contexto = contexto;
        Config = config;
    }

    // Datos de la cuenta/QR donde pagar (se configuran en appsettings: "Pagos:Instrucciones")
    [HttpGet("Instrucciones")]
    [Authorize(Roles = Permisos.RolAnunciante)]
    public IActionResult Instrucciones() => Ok(new ResponseAPI<string>
    {
        EsCorrecto = true,
        Valor = Config["Pagos:Instrucciones"] ?? "Consulte los datos de pago con el administrador."
    });

    [HttpPost("Solicitar")]
    [Authorize(Roles = Permisos.RolAnunciante)]
    public async Task<IActionResult> Solicitar([FromBody] SolicitudPlanDTO Datos)
    {
        if (Validacion.PrimerError(Datos) is { } Error) return BadRequest(Fallo(Error));

        var IdTrabajador = User.IdTrabajador() ?? 0;
        var Plan = await Contexto.Planes.FirstOrDefaultAsync(p => p.Id == Datos.IdPlan && p.Activo);
        if (Plan is null) return BadRequest(Fallo("Plan no disponible"));
        if (Plan.PrecioMensualBs == 0) return BadRequest(Fallo("Ese plan es gratuito, no requiere pago"));
        if (await Contexto.Suscripciones.AnyAsync(s => s.IdTrabajador == IdTrabajador && s.Estado == Suscripcion.Pendiente))
            return BadRequest(Fallo("Ya tiene un pago en revisión. Espere la confirmación."));

        Contexto.Suscripciones.Add(new Suscripcion
        {
            IdTrabajador = IdTrabajador,
            IdPlan = Plan.Id,
            Estado = Suscripcion.Pendiente,
            MontoBs = Plan.PrecioMensualBs,
            MetodoPago = Datos.MetodoPago,
            ReferenciaPago = Datos.ReferenciaPago.Trim(),
            FechaSolicitud = DateTime.Now
        });
        await Contexto.SaveChangesAsync();
        return Ok(new ResponseAPI<int> { EsCorrecto = true, Mensaje = "Pago informado. Le avisaremos cuando se confirme y se emita la factura." });
    }

    [HttpGet("Mias")]
    [Authorize(Roles = Permisos.RolAnunciante)]
    public async Task<IActionResult> Mias()
    {
        var IdTrabajador = User.IdTrabajador() ?? 0;
        var Lista = await Proyectar(Contexto.Suscripciones.Where(s => s.IdTrabajador == IdTrabajador)).ToListAsync();
        return Ok(new ResponseAPI<List<SuscripcionDTO>> { EsCorrecto = true, Valor = Lista });
    }

    [HttpGet("Lista")]
    [Authorize(Roles = Permisos.RolAdmin)]
    public async Task<IActionResult> Lista(string? estado)
    {
        var Consulta = Contexto.Suscripciones.AsQueryable();
        if (!string.IsNullOrWhiteSpace(estado)) Consulta = Consulta.Where(s => s.Estado == estado);
        var Lista = await Proyectar(Consulta).ToListAsync();
        return Ok(new ResponseAPI<List<SuscripcionDTO>> { EsCorrecto = true, Valor = Lista });
    }

    [HttpPut("Aprobar/{id:int}")]
    [Authorize(Roles = Permisos.RolAdmin)]
    public async Task<IActionResult> Aprobar(int id, [FromBody] AprobarPagoDTO Datos)
    {
        if (Validacion.PrimerError(Datos) is { } Error) return BadRequest(Fallo(Error));

        var Solicitud = await Contexto.Suscripciones.FirstOrDefaultAsync(s => s.Id == id);
        if (Solicitud is null) return NotFound(Fallo("Solicitud no encontrada"));
        if (Solicitud.Estado != Suscripcion.Pendiente) return BadRequest(Fallo("La solicitud ya fue procesada"));

        // Si renueva el MISMO plan antes de que venza, el nuevo periodo empieza al terminar el actual
        var Ahora = DateTime.Now;
        var Anteriores = await Contexto.Suscripciones
            .Where(s => s.IdTrabajador == Solicitud.IdTrabajador && s.Estado == Suscripcion.Activa)
            .ToListAsync();
        var Inicio = Anteriores
            .Where(s => s.IdPlan == Solicitud.IdPlan && s.FechaFin > Ahora)
            .Select(s => s.FechaFin!.Value)
            .DefaultIfEmpty(Ahora)
            .Max();
        foreach (var Anterior in Anteriores) Anterior.Estado = Suscripcion.Reemplazada;

        Solicitud.Estado = Suscripcion.Activa;
        Solicitud.NumeroFactura = Datos.NumeroFactura.Trim();
        Solicitud.FechaInicio = Ahora;
        Solicitud.FechaFin = Inicio.AddDays(DiasPorPeriodo);
        await Contexto.SaveChangesAsync();
        return Ok(new ResponseAPI<int> { EsCorrecto = true, Valor = id, Mensaje = $"Plan activo hasta {Solicitud.FechaFin:dd/MM/yyyy}" });
    }

    [HttpPut("Rechazar/{id:int}")]
    [Authorize(Roles = Permisos.RolAdmin)]
    public async Task<IActionResult> Rechazar(int id, [FromBody] MotivoDTO Datos)
    {
        if (Validacion.PrimerError(Datos) is { } Error) return BadRequest(Fallo(Error));

        var Solicitud = await Contexto.Suscripciones.FirstOrDefaultAsync(s => s.Id == id);
        if (Solicitud is null) return NotFound(Fallo("Solicitud no encontrada"));
        if (Solicitud.Estado != Suscripcion.Pendiente) return BadRequest(Fallo("La solicitud ya fue procesada"));

        Solicitud.Estado = Suscripcion.Rechazada;
        Solicitud.Observacion = Datos.Motivo.Trim();
        await Contexto.SaveChangesAsync();
        return Ok(new ResponseAPI<int> { EsCorrecto = true, Valor = id, Mensaje = "Solicitud rechazada" });
    }

    private static IQueryable<SuscripcionDTO> Proyectar(IQueryable<Suscripcion> Origen) =>
        Origen.OrderByDescending(s => s.FechaSolicitud).Select(s => new SuscripcionDTO
        {
            Id = s.Id,
            Plan = s.IdPlanNavigation.Nombre,
            Anunciante = s.IdTrabajadorNavigation.Nombre + " " + s.IdTrabajadorNavigation.Apellido,
            NitAnunciante = s.IdTrabajadorNavigation.Nit,
            Estado = s.Estado,
            MontoBs = s.MontoBs,
            MetodoPago = s.MetodoPago,
            ReferenciaPago = s.ReferenciaPago,
            NumeroFactura = s.NumeroFactura,
            Observacion = s.Observacion,
            FechaSolicitud = s.FechaSolicitud,
            FechaInicio = s.FechaInicio,
            FechaFin = s.FechaFin
        });

    private static ResponseAPI<int> Fallo(string Mensaje) => new() { EsCorrecto = false, Mensaje = Mensaje };
}
