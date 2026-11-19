using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TerraNova.Api.Models;
using TerraNova.Api.Services;
using TerraNova.Shared;

namespace TerraNova.Api.Controllers;

// Bandeja de consultas que llegan desde el sitio publico.
// Admin ve todas; un agente solo las de SUS propiedades.
[Route("api/[controller]")]
[ApiController]
[Authorize]
public class ConsultaController : ControllerBase
{
    private static readonly string[] EstadosValidos = ["Nueva", "Atendida", "Descartada"];

    private readonly TerraNovaDbContext Contexto;

    public ConsultaController(TerraNovaDbContext contexto) => Contexto = contexto;

    [HttpGet("Lista")]
    public async Task<IActionResult> Lista(string? estado)
    {
        var Consulta = Contexto.Consultas.AsNoTracking();
        if (!User.EsAdmin())
        {
            var IdTrabajador = User.IdTrabajador();
            Consulta = Consulta.Where(c => c.IdPropiedadNavigation.IdTrabajador == IdTrabajador);
        }
        if (!string.IsNullOrWhiteSpace(estado)) Consulta = Consulta.Where(c => c.Estado == estado);

        var Lista = await Consulta
            .OrderByDescending(c => c.FechaCreacion)
            .Select(c => new ConsultaDTO
            {
                Id = c.Id,
                IdPropiedad = c.IdPropiedad,
                TituloPropiedad = c.IdPropiedadNavigation.Titulo,
                Tipo = c.Tipo,
                Nombre = c.Nombre,
                Telefono = c.Telefono,
                Email = c.Email,
                Mensaje = c.Mensaje,
                FechaPreferida = c.FechaPreferida,
                Estado = c.Estado,
                FechaCreacion = c.FechaCreacion
            })
            .ToListAsync();
        return Ok(new ResponseAPI<List<ConsultaDTO>> { EsCorrecto = true, Valor = Lista });
    }

    // PUT api/Consulta/CambiarEstado/5?estado=Atendida
    [HttpPut("CambiarEstado/{id:int}")]
    public async Task<IActionResult> CambiarEstado(int id, string estado)
    {
        if (!EstadosValidos.Contains(estado))
            return BadRequest(new ResponseAPI<int> { EsCorrecto = false, Mensaje = "Estado inválido" });

        var Consulta = await Contexto.Consultas.Include(c => c.IdPropiedadNavigation).FirstOrDefaultAsync(c => c.Id == id);
        if (Consulta is null)
            return NotFound(new ResponseAPI<int> { EsCorrecto = false, Mensaje = "Consulta no encontrada" });
        if (!User.PuedeGestionar(Consulta.IdPropiedadNavigation.IdTrabajador))
            return this.Prohibido("Solo puede gestionar las consultas de sus propiedades");

        Consulta.Estado = estado;
        await Contexto.SaveChangesAsync();
        return Ok(new ResponseAPI<int> { EsCorrecto = true, Valor = id, Mensaje = "Estado actualizado" });
    }
}
