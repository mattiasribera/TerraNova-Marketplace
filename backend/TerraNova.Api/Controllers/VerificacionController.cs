using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TerraNova.Api.Models;
using TerraNova.Api.Services;
using TerraNova.Shared;

namespace TerraNova.Api.Controllers;

// El admin revisa a los anunciantes nuevos (CI, NIT, contacto) antes de que sus avisos sean publicos.
// No se guardan fotos del CI: la verificacion se hace por contacto directo / consulta al padron.
[Route("api/[controller]")]
[ApiController]
[Authorize(Roles = Permisos.RolAdmin)]
public class VerificacionController : ControllerBase
{
    private readonly TerraNovaDbContext Contexto;

    public VerificacionController(TerraNovaDbContext contexto) => Contexto = contexto;

    [HttpGet("Pendientes")]
    public async Task<IActionResult> Pendientes()
    {
        var Lista = await Contexto.Trabajadores.AsNoTracking()
            .Where(t => t.Cargo == Permisos.CargoAnunciante && !t.Verificado && t.Activo)
            .OrderBy(t => t.FechaContratacion)
            .Select(t => new AnunciantePendienteDTO
            {
                IdTrabajador = t.Id,
                NombreCompleto = t.Nombre + " " + t.Apellido,
                Ci = t.Ci,
                Nit = t.Nit,
                Telefono = t.Telefono,
                Email = t.Email,
                FechaRegistro = t.FechaContratacion,
                Propiedades = t.Propiedades.Count,
                ObservacionVerificacion = t.ObservacionVerificacion
            })
            .ToListAsync();
        return Ok(new ResponseAPI<List<AnunciantePendienteDTO>> { EsCorrecto = true, Valor = Lista });
    }

    [HttpPut("Aprobar/{idTrabajador:int}")]
    public async Task<IActionResult> Aprobar(int idTrabajador)
    {
        var T = await Buscar(idTrabajador);
        if (T is null) return NotFound(Fallo("Anunciante no encontrado"));
        T.Verificado = true;
        T.FechaVerificacion = DateTime.Now;
        T.ObservacionVerificacion = null;
        await Contexto.SaveChangesAsync();
        return Ok(new ResponseAPI<int> { EsCorrecto = true, Valor = idTrabajador, Mensaje = "Anunciante verificado: sus avisos ya son públicos" });
    }

    // Deja la cuenta sin verificar con el motivo, para que el anunciante corrija sus datos
    [HttpPut("Observar/{idTrabajador:int}")]
    public async Task<IActionResult> Observar(int idTrabajador, [FromBody] MotivoDTO Datos)
    {
        if (Validacion.PrimerError(Datos) is { } Error) return BadRequest(Fallo(Error));
        var T = await Buscar(idTrabajador);
        if (T is null) return NotFound(Fallo("Anunciante no encontrado"));
        T.Verificado = false;
        T.FechaVerificacion = null;
        T.ObservacionVerificacion = Datos.Motivo.Trim();
        await Contexto.SaveChangesAsync();
        return Ok(new ResponseAPI<int> { EsCorrecto = true, Valor = idTrabajador, Mensaje = "Observación enviada al anunciante" });
    }

    private Task<Trabajador?> Buscar(int Id) =>
        Contexto.Trabajadores.FirstOrDefaultAsync(t => t.Id == Id && t.Cargo == Permisos.CargoAnunciante);

    private static ResponseAPI<int> Fallo(string Mensaje) => new() { EsCorrecto = false, Mensaje = Mensaje };
}
