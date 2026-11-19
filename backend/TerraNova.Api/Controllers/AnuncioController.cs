using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TerraNova.Api.Models;
using TerraNova.Api.Services;
using TerraNova.Shared;

namespace TerraNova.Api.Controllers;

// Propiedades del anunciante conectado. Cada consulta filtra por SU IdTrabajador (del token),
// asi nunca puede ver ni tocar avisos de otros.
[Route("api/[controller]")]
[ApiController]
[Authorize(Roles = Permisos.RolAnunciante)]
public class AnuncioController : ControllerBase
{
    private readonly TerraNovaDbContext Contexto;
    private readonly ServicioPlanes Planes;
    private readonly ServicioImagenes Imagenes;

    public AnuncioController(TerraNovaDbContext contexto, ServicioPlanes planes, ServicioImagenes imagenes)
    {
        Contexto = contexto;
        Planes = planes;
        Imagenes = imagenes;
    }

    private int IdPropio => User.IdTrabajador() ?? 0;

    // Solo se aceptan fotos subidas con api/Imagen/Subir/propiedades (nada de URLs externas ni otras carpetas)
    private static readonly System.Text.RegularExpressions.Regex FotoValida =
        new(@"^imagenes/propiedades/[0-9a-f]{32}\.(jpg|png|webp)$");

    private static string? ValidarFoto(AnuncioDTO D) =>
        string.IsNullOrWhiteSpace(D.ImagenUrl) || FotoValida.IsMatch(D.ImagenUrl) ? null : "Foto inválida: súbala desde el formulario";

    [HttpGet("Mios")]
    public async Task<IActionResult> Mios()
    {
        var Lista = await Proyectar(Contexto.Propiedades.AsNoTracking().Where(p => p.IdTrabajador == IdPropio)).ToListAsync();
        return Ok(new ResponseAPI<List<AnuncioDTO>> { EsCorrecto = true, Valor = Lista });
    }

    // Tambien la usa AdminController para la ficha del anunciante
    public static IQueryable<AnuncioDTO> Proyectar(IQueryable<Propiedad> Origen) =>
        Origen
            .OrderByDescending(p => p.FechaPublicacion)
            .Select(p => new AnuncioDTO
            {
                Id = p.Id,
                Titulo = p.Titulo,
                Tipo = p.Tipo,
                TipoOperacion = p.TipoOperacion,
                Direccion = p.Direccion,
                Zona = p.Zona,
                Precio = p.Precio,
                AreaM2 = p.AreaM2,
                Habitaciones = p.Habitaciones,
                Banios = p.Banios,
                Garajes = p.Garajes,
                Estado = p.Estado,
                Descripcion = p.Descripcion,
                ImagenUrl = p.ImagenUrl,
                Latitud = p.Latitud,
                Longitud = p.Longitud,
                Destacada = p.Destacada,
                FolioReal = p.FolioReal,
                FechaPublicacion = p.FechaPublicacion,
                ConsultasNuevas = p.Consultas.Count(c => c.Estado == "Nueva"),
                DocumentacionVerificada = p.Documentos.Any(d => d.Tipo == Documento.TipoFolioReal && d.Estado == Documento.Aprobado),
                DocumentosPendientes = p.Documentos.Count(d => d.Estado == Documento.Pendiente)
            });

    [HttpPost("Guardar")]
    public async Task<IActionResult> Guardar([FromBody] AnuncioDTO Datos)
    {
        Datos.Id = 0;
        if ((Validacion.PrimerError(Datos) ?? ValidarFoto(Datos)) is { } Error) return BadRequest(Fallo(Error));
        if (await Planes.ValidarLimites(IdPropio, Datos) is { } Limite) return BadRequest(Fallo(Limite));

        var Propiedad = new Propiedad { IdTrabajador = IdPropio, FechaPublicacion = DateTime.Now };
        Copiar(Datos, Propiedad);
        Contexto.Propiedades.Add(Propiedad);
        await Contexto.SaveChangesAsync();
        return Ok(new ResponseAPI<int> { EsCorrecto = true, Valor = Propiedad.Id, Mensaje = "Anuncio guardado" });
    }

    [HttpPut("Modificar/{id:int}")]
    public async Task<IActionResult> Modificar(int id, [FromBody] AnuncioDTO Datos)
    {
        Datos.Id = id;
        if ((Validacion.PrimerError(Datos) ?? ValidarFoto(Datos)) is { } Error) return BadRequest(Fallo(Error));

        var Propiedad = await Contexto.Propiedades.FirstOrDefaultAsync(p => p.Id == id && p.IdTrabajador == IdPropio);
        if (Propiedad is null) return NotFound(Fallo("Anuncio no encontrado"));
        if (await Planes.ValidarLimites(IdPropio, Datos) is { } Limite) return BadRequest(Fallo(Limite));

        var FotoAnterior = Propiedad.ImagenUrl;
        Copiar(Datos, Propiedad);
        await Contexto.SaveChangesAsync();
        // La foto vieja se borra solo si ninguna otra propiedad la usa
        if (FotoAnterior != Propiedad.ImagenUrl && !await Contexto.Propiedades.AnyAsync(p => p.ImagenUrl == FotoAnterior))
            Imagenes.Eliminar(FotoAnterior);
        return Ok(new ResponseAPI<int> { EsCorrecto = true, Valor = id, Mensaje = "Anuncio actualizado" });
    }

    // Retirar = deja de mostrarse y libera el cupo del plan (se conserva el historial de consultas)
    [HttpPut("Retirar/{id:int}")]
    public async Task<IActionResult> Retirar(int id)
    {
        var Propiedad = await Contexto.Propiedades.FirstOrDefaultAsync(p => p.Id == id && p.IdTrabajador == IdPropio);
        if (Propiedad is null) return NotFound(Fallo("Anuncio no encontrado"));
        Propiedad.Estado = "Retirada";
        Propiedad.Destacada = false;
        await Contexto.SaveChangesAsync();
        return Ok(new ResponseAPI<int> { EsCorrecto = true, Valor = id, Mensaje = "Anuncio retirado" });
    }

    private static void Copiar(AnuncioDTO D, Propiedad P)
    {
        P.Titulo = D.Titulo.Trim();
        P.Tipo = D.Tipo;
        P.TipoOperacion = D.TipoOperacion;
        P.Direccion = D.Direccion.Trim();
        P.Zona = D.Zona.Trim();
        P.Precio = D.Precio;
        P.AreaM2 = D.AreaM2;
        P.Habitaciones = D.Habitaciones;
        P.Banios = D.Banios;
        P.Garajes = D.Garajes;
        P.Estado = D.Estado;
        P.Descripcion = string.IsNullOrWhiteSpace(D.Descripcion) ? null : D.Descripcion.Trim();
        P.ImagenUrl = string.IsNullOrWhiteSpace(D.ImagenUrl) ? null : D.ImagenUrl;
        P.Latitud = D.Latitud;
        P.Longitud = D.Longitud;
        P.Destacada = D.Destacada && ServicioPlanes.EstadosActivos.Contains(D.Estado);
        P.FolioReal = string.IsNullOrWhiteSpace(D.FolioReal) ? null : D.FolioReal.Trim();
    }

    private static ResponseAPI<int> Fallo(string Mensaje) => new() { EsCorrecto = false, Mensaje = Mensaje };
}
