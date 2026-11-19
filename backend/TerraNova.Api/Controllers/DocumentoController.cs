using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TerraNova.Api.Models;
using TerraNova.Api.Services;
using TerraNova.Shared;

namespace TerraNova.Api.Controllers;

// Documentos PRIVADOS de cada propiedad: solo los ven su anunciante y el Admin, y siempre con marca de agua.
[Route("api/[controller]")]
[ApiController]
[Authorize(Roles = Permisos.RolAnunciante + "," + Permisos.RolAdmin)]
public class DocumentoController : ControllerBase
{
    private readonly TerraNovaDbContext Contexto;
    private readonly ServicioDocumentos Documentos;

    public DocumentoController(TerraNovaDbContext contexto, ServicioDocumentos documentos)
    {
        Contexto = contexto;
        Documentos = documentos;
    }

    // true si el usuario es Admin o el dueño de la propiedad
    private bool PuedeVer(int IdTrabajadorDueno) => User.EsAdmin() || User.IdTrabajador() == IdTrabajadorDueno;

    [HttpGet("Propiedad/{idPropiedad:int}")]
    public async Task<IActionResult> DePropiedad(int idPropiedad)
    {
        var Dueno = await Contexto.Propiedades.Where(p => p.Id == idPropiedad).Select(p => (int?)p.IdTrabajador).FirstOrDefaultAsync();
        if (Dueno is null || !PuedeVer(Dueno.Value)) return NotFound(Fallo("Propiedad no encontrada"));

        var Lista = await Proyectar(Contexto.Documentos.Where(d => d.IdPropiedad == idPropiedad)).ToListAsync();
        return Ok(new ResponseAPI<List<DocumentoDTO>> { EsCorrecto = true, Valor = Lista });
    }

    // POST api/Documento/Subir/5?tipo=FolioReal  (multipart, campo "archivo"). Solo el dueño.
    [HttpPost("Subir/{idPropiedad:int}")]
    [Authorize(Roles = Permisos.RolAnunciante)]
    [RequestSizeLimit(ServicioDocumentos.TamanoMaximo + 64 * 1024)]
    public async Task<IActionResult> Subir(int idPropiedad, string tipo, IFormFile? archivo)
    {
        if (!Documento.Tipos.Contains(tipo)) return BadRequest(Fallo("Tipo de documento inválido"));
        if (archivo is null) return BadRequest(Fallo("Adjunte el archivo"));

        var Propiedad = await Contexto.Propiedades.FirstOrDefaultAsync(p => p.Id == idPropiedad && p.IdTrabajador == User.IdTrabajador());
        if (Propiedad is null) return NotFound(Fallo("Propiedad no encontrada"));
        if (await Contexto.Documentos.CountAsync(d => d.IdPropiedad == idPropiedad) >= ServicioDocumentos.MaximoPorPropiedad)
            return BadRequest(Fallo($"Máximo {ServicioDocumentos.MaximoPorPropiedad} documentos por propiedad"));

        string Archivo;
        try
        {
            Archivo = await Documentos.Guardar(archivo);
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(Fallo(ex.Message));
        }

        var Nuevo = new Documento
        {
            IdPropiedad = idPropiedad,
            Tipo = tipo,
            Archivo = Archivo,
            NombreOriginal = Path.GetFileName(archivo.FileName).Length > 200 ? Path.GetFileName(archivo.FileName)[..200] : Path.GetFileName(archivo.FileName),
            TamanoBytes = archivo.Length,
            Estado = Documento.Pendiente,
            FechaSubida = DateTime.Now
        };
        Contexto.Documentos.Add(Nuevo);
        await Contexto.SaveChangesAsync();

        var Dto = await Proyectar(Contexto.Documentos.Where(d => d.Id == Nuevo.Id)).FirstAsync();
        return Ok(new ResponseAPI<DocumentoDTO> { EsCorrecto = true, Valor = Dto, Mensaje = "Documento subido. Queda en revisión." });
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Eliminar(int id)
    {
        var Doc = await Contexto.Documentos.Include(d => d.IdPropiedadNavigation).FirstOrDefaultAsync(d => d.Id == id);
        if (Doc is null || !PuedeVer(Doc.IdPropiedadNavigation.IdTrabajador)) return NotFound(Fallo("Documento no encontrado"));
        if (!User.EsAdmin() && Doc.Estado == Documento.Aprobado)
            return BadRequest(Fallo("Un documento aprobado no se puede borrar. Pida la baja al administrador."));

        Contexto.Documentos.Remove(Doc);
        await Contexto.SaveChangesAsync();
        Documentos.Eliminar(Doc.Archivo);
        return Ok(new ResponseAPI<int> { EsCorrecto = true, Valor = id, Mensaje = "Documento eliminado" });
    }

    // Imagen con marca de agua (nunca el original). No se guarda en cache del navegador.
    [HttpGet("Ver/{id:int}")]
    public async Task<IActionResult> Ver(int id)
    {
        var Doc = await Contexto.Documentos.Include(d => d.IdPropiedadNavigation).AsNoTracking().FirstOrDefaultAsync(d => d.Id == id);
        if (Doc is null || !PuedeVer(Doc.IdPropiedadNavigation.IdTrabajador)) return NotFound(Fallo("Documento no encontrado"));

        var Copia = Documentos.CopiaConMarca(Doc.Archivo, User.FindFirstValue(ClaimTypes.Name) ?? "usuario");
        if (Copia is null) return NotFound(Fallo("El archivo ya no está disponible"));

        Response.Headers.CacheControl = "no-store";
        Response.Headers["X-Content-Type-Options"] = "nosniff";
        return File(Copia, "image/jpeg");
    }

    // ===== Revision (Admin) =====

    [HttpGet("Pendientes")]
    [Authorize(Roles = Permisos.RolAdmin)]
    public async Task<IActionResult> Pendientes()
    {
        var Lista = await Proyectar(Contexto.Documentos.Where(d => d.Estado == Documento.Pendiente)).ToListAsync();
        return Ok(new ResponseAPI<List<DocumentoDTO>> { EsCorrecto = true, Valor = Lista });
    }

    [HttpPut("Aprobar/{id:int}")]
    [Authorize(Roles = Permisos.RolAdmin)]
    public Task<IActionResult> Aprobar(int id) => Revisar(id, Documento.Aprobado, null);

    [HttpPut("Rechazar/{id:int}")]
    [Authorize(Roles = Permisos.RolAdmin)]
    public async Task<IActionResult> Rechazar(int id, [FromBody] MotivoDTO Datos)
    {
        if (Validacion.PrimerError(Datos) is { } Error) return BadRequest(Fallo(Error));
        return await Revisar(id, Documento.Rechazado, Datos.Motivo.Trim());
    }

    private async Task<IActionResult> Revisar(int Id, string Estado, string? Observacion)
    {
        var Doc = await Contexto.Documentos.FirstOrDefaultAsync(d => d.Id == Id);
        if (Doc is null) return NotFound(Fallo("Documento no encontrado"));
        Doc.Estado = Estado;
        Doc.Observacion = Observacion;
        Doc.FechaRevision = DateTime.Now;
        await Contexto.SaveChangesAsync();
        return Ok(new ResponseAPI<int> { EsCorrecto = true, Valor = Id, Mensaje = Estado == Documento.Aprobado ? "Documento aprobado" : "Documento rechazado" });
    }

    public static IQueryable<DocumentoDTO> Proyectar(IQueryable<Documento> Origen) =>
        Origen.OrderByDescending(d => d.FechaSubida).Select(d => new DocumentoDTO
        {
            Id = d.Id,
            IdPropiedad = d.IdPropiedad,
            TituloPropiedad = d.IdPropiedadNavigation.Titulo,
            IdTrabajador = d.IdPropiedadNavigation.IdTrabajador,
            Anunciante = d.IdPropiedadNavigation.IdTrabajadorNavigation.Nombre + " " + d.IdPropiedadNavigation.IdTrabajadorNavigation.Apellido,
            Tipo = d.Tipo,
            NombreOriginal = d.NombreOriginal,
            TamanoBytes = d.TamanoBytes,
            Estado = d.Estado,
            Observacion = d.Observacion,
            FechaSubida = d.FechaSubida,
            FechaRevision = d.FechaRevision
        });

    private static ResponseAPI<int> Fallo(string Mensaje) => new() { EsCorrecto = false, Mensaje = Mensaje };
}
