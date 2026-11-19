using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TerraNova.Api.Models;
using TerraNova.Api.Services;
using TerraNova.Shared;

namespace TerraNova.Api.Controllers;

// Documentos PRIVADOS (de una propiedad o de la cuenta: CI). Solo los ven su dueño y el Admin,
// siempre con marca de agua. Aprobar exige confirmar el checklist del tipo de documento.
[Route("api/[controller]")]
[ApiController]
[Authorize(Roles = Permisos.RolAnunciante + "," + Permisos.RolAdmin)]
public class DocumentoController : ControllerBase
{
    private readonly TerraNovaDbContext Contexto;
    private readonly ServicioDocumentos Documentos;
    private readonly ServicioVerificacion Verificacion;

    public DocumentoController(TerraNovaDbContext contexto, ServicioDocumentos documentos, ServicioVerificacion verificacion)
    {
        Contexto = contexto;
        Documentos = documentos;
        Verificacion = verificacion;
    }

    private string Usuario => User.FindFirstValue(ClaimTypes.Name) ?? "usuario";

    // true si es Admin o el dueño del documento
    private bool PuedeVer(int? IdTrabajadorDueno) => User.EsAdmin() || (IdTrabajadorDueno is not null && User.IdTrabajador() == IdTrabajadorDueno);

    [HttpGet("Checklist")]
    public IActionResult Checklist() =>
        Ok(new ResponseAPI<Dictionary<string, ChecklistItemDTO[]>> { EsCorrecto = true, Valor = ServicioVerificacion.Checklists });

    [HttpGet("Propiedad/{idPropiedad:int}")]
    public async Task<IActionResult> DePropiedad(int idPropiedad)
    {
        var Dueno = await Contexto.Propiedades.Where(p => p.Id == idPropiedad).Select(p => (int?)p.IdTrabajador).FirstOrDefaultAsync();
        if (Dueno is null || !PuedeVer(Dueno)) return NotFound(Fallo("Propiedad no encontrada"));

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
        var Propiedad = await Contexto.Propiedades.FirstOrDefaultAsync(p => p.Id == idPropiedad && p.IdTrabajador == User.IdTrabajador());
        if (Propiedad is null) return NotFound(Fallo("Propiedad no encontrada"));
        if (await Contexto.Documentos.CountAsync(d => d.IdPropiedad == idPropiedad) >= ServicioDocumentos.MaximoPorPropiedad)
            return BadRequest(Fallo($"Máximo {ServicioDocumentos.MaximoPorPropiedad} documentos por propiedad"));

        return await Crear(archivo, tipo, idPropiedad);
    }

    // POST api/Documento/SubirCuenta?tipo=CiAnverso  Documentos de identidad del anunciante.
    // Un CI nuevo reemplaza al anterior del mismo lado si todavia no fue aprobado.
    [HttpPost("SubirCuenta")]
    [Authorize(Roles = Permisos.RolAnunciante)]
    [RequestSizeLimit(ServicioDocumentos.TamanoMaximo + 64 * 1024)]
    public async Task<IActionResult> SubirCuenta(string tipo, IFormFile? archivo)
    {
        if (!Documento.TiposCuenta.Contains(tipo)) return BadRequest(Fallo("Tipo de documento inválido"));
        var IdPropio = User.IdTrabajador();
        var Anteriores = await Contexto.Documentos.Where(d => d.IdTrabajador == IdPropio && d.IdPropiedad == null && d.Tipo == tipo).ToListAsync();
        if (Anteriores.Any(d => d.Estado == Documento.Aprobado))
            return BadRequest(Fallo("Ese lado del CI ya fue aprobado. Si necesita cambiarlo, contacte al equipo."));

        var Respuesta = await Crear(archivo, tipo, null);
        if (Respuesta is OkObjectResult)
        {
            Contexto.Documentos.RemoveRange(Anteriores);
            await Contexto.SaveChangesAsync();
            foreach (var Anterior in Anteriores) Documentos.Eliminar(Anterior.Archivo);
        }
        return Respuesta;
    }

    private async Task<IActionResult> Crear(IFormFile? Archivo, string Tipo, int? IdPropiedad)
    {
        if (Archivo is null) return BadRequest(Fallo("Adjunte el archivo"));
        string Guardado;
        try
        {
            Guardado = await Documentos.Guardar(Archivo);
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(Fallo(ex.Message));
        }

        var Nombre = Path.GetFileName(Archivo.FileName);
        var Nuevo = new Documento
        {
            IdPropiedad = IdPropiedad,
            IdTrabajador = User.IdTrabajador(),
            Tipo = Tipo,
            Archivo = Guardado,
            NombreOriginal = Nombre.Length > 200 ? Nombre[..200] : Nombre,
            TamanoBytes = Archivo.Length,
            Estado = Documento.Pendiente,
            FechaSubida = DateTime.Now
        };
        Contexto.Documentos.Add(Nuevo);
        Verificacion.Registrar(Nuevo.IdTrabajador!.Value, Usuario, "Documento subido", $"{Tipo}: {Nuevo.NombreOriginal}");
        await Contexto.SaveChangesAsync();

        var Dto = await Proyectar(Contexto.Documentos.Where(d => d.Id == Nuevo.Id)).FirstAsync();
        return Ok(new ResponseAPI<DocumentoDTO> { EsCorrecto = true, Valor = Dto, Mensaje = "Documento subido. Queda en revisión." });
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Eliminar(int id)
    {
        var Doc = await Contexto.Documentos.FirstOrDefaultAsync(d => d.Id == id);
        if (Doc is null || !PuedeVer(Doc.IdTrabajador)) return NotFound(Fallo("Documento no encontrado"));
        if (!User.EsAdmin() && Doc.Estado == Documento.Aprobado)
            return BadRequest(Fallo("Un documento aprobado no se puede borrar. Pida la baja al administrador."));

        Contexto.Documentos.Remove(Doc);
        if (Doc.IdTrabajador is int Dueno) Verificacion.Registrar(Dueno, Usuario, "Documento eliminado", $"{Doc.Tipo}: {Doc.NombreOriginal}");
        await Contexto.SaveChangesAsync();
        Documentos.Eliminar(Doc.Archivo);
        return Ok(new ResponseAPI<int> { EsCorrecto = true, Valor = id, Mensaje = "Documento eliminado" });
    }

    // Imagen con marca de agua (nunca el original). No se guarda en cache del navegador.
    [HttpGet("Ver/{id:int}")]
    public async Task<IActionResult> Ver(int id)
    {
        var Doc = await Contexto.Documentos.AsNoTracking().FirstOrDefaultAsync(d => d.Id == id);
        if (Doc is null || !PuedeVer(Doc.IdTrabajador)) return NotFound(Fallo("Documento no encontrado"));

        var Copia = Documentos.CopiaConMarca(Doc.Archivo, Usuario);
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

    // Aprobar exige confirmar TODOS los items del checklist de su tipo
    [HttpPut("Aprobar/{id:int}")]
    [Authorize(Roles = Permisos.RolAdmin)]
    public async Task<IActionResult> Aprobar(int id, [FromBody] AprobarDocumentoDTO? Datos)
    {
        var Doc = await Contexto.Documentos.FirstOrDefaultAsync(d => d.Id == id);
        if (Doc is null) return NotFound(Fallo("Documento no encontrado"));

        var Requeridos = ServicioVerificacion.Checklists.GetValueOrDefault(Doc.Tipo) ?? [];
        var Confirmados = (Datos?.Checks ?? []).ToHashSet();
        var Faltan = Requeridos.Where(c => !Confirmados.Contains(c.Codigo)).Select(c => c.Texto).ToList();
        if (Faltan.Count > 0) return BadRequest(Fallo("Falta confirmar: " + string.Join("; ", Faltan)));

        Doc.ChecksCumplidos = string.Join(",", Requeridos.Select(c => c.Codigo));
        return await Revisar(Doc, Documento.Aprobado, null);
    }

    [HttpPut("Rechazar/{id:int}")]
    [Authorize(Roles = Permisos.RolAdmin)]
    public async Task<IActionResult> Rechazar(int id, [FromBody] MotivoDTO Datos)
    {
        if (Validacion.PrimerError(Datos) is { } Error) return BadRequest(Fallo(Error));
        var Doc = await Contexto.Documentos.FirstOrDefaultAsync(d => d.Id == id);
        if (Doc is null) return NotFound(Fallo("Documento no encontrado"));
        Doc.ChecksCumplidos = null;
        return await Revisar(Doc, Documento.Rechazado, Datos.Motivo.Trim());
    }

    private async Task<IActionResult> Revisar(Documento Doc, string Estado, string? Observacion)
    {
        Doc.Estado = Estado;
        Doc.Observacion = Observacion;
        Doc.FechaRevision = DateTime.Now;
        Doc.RevisadoPor = Usuario;
        if (Doc.IdTrabajador is int Dueno)
            Verificacion.Registrar(Dueno, Usuario, Estado == Documento.Aprobado ? "Documento aprobado" : "Documento rechazado",
                $"{Doc.Tipo}: {Doc.NombreOriginal}" + (Observacion is null ? "" : $" — {Observacion}"));
        await Contexto.SaveChangesAsync();
        return Ok(new ResponseAPI<int> { EsCorrecto = true, Valor = Doc.Id, Mensaje = Estado == Documento.Aprobado ? "Documento aprobado" : "Documento rechazado" });
    }

    public static IQueryable<DocumentoDTO> Proyectar(IQueryable<Documento> Origen) =>
        Origen.OrderByDescending(d => d.FechaSubida).Select(d => new DocumentoDTO
        {
            Id = d.Id,
            IdPropiedad = d.IdPropiedad,
            TituloPropiedad = d.IdPropiedad == null ? "Identidad del anunciante" : d.IdPropiedadNavigation!.Titulo,
            IdTrabajador = d.IdTrabajador ?? 0,
            Anunciante = d.IdTrabajadorNavigation == null ? "" : d.IdTrabajadorNavigation.Nombre + " " + d.IdTrabajadorNavigation.Apellido,
            Tipo = d.Tipo,
            NombreOriginal = d.NombreOriginal,
            TamanoBytes = d.TamanoBytes,
            Estado = d.Estado,
            Observacion = d.Observacion,
            FechaSubida = d.FechaSubida,
            FechaRevision = d.FechaRevision,
            ChecksCumplidos = d.ChecksCumplidos == null ? new List<string>() : d.ChecksCumplidos.Split(',', StringSplitOptions.None).ToList(),
            RevisadoPor = d.RevisadoPor
        });

    private static ResponseAPI<int> Fallo(string Mensaje) => new() { EsCorrecto = false, Mensaje = Mensaje };
}
