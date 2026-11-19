using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using TerraNova.Api.Models;
using TerraNova.Api.Services;
using TerraNova.Shared;

namespace TerraNova.Api.Controllers;

// Endpoints del sitio publico: no requieren login.
// Nunca devuelven datos privados (CI, comision, email del agente) ni detalles de errores internos.
[Route("api/[controller]")]
[ApiController]
[AllowAnonymous]
public class PublicoController : ControllerBase
{
    // Estados que se muestran en el catalogo (las vendidas ya no se ofrecen)
    private static readonly string[] EstadosVisibles = ["Disponible", "Reservada"];
    private const int TamanioMaximo = 48;

    private readonly TerraNovaDbContext Contexto;
    private readonly ILogger<PublicoController> Log;

    public PublicoController(TerraNovaDbContext contexto, ILogger<PublicoController> log)
    {
        Contexto = contexto;
        Log = log;
    }

    // GET api/Publico/Propiedades?operacion=Venta&tipo=Casa&zona=Norte&precioMin=0&precioMax=100000&habitaciones=2&orden=precio_asc&pagina=1&tamanio=12
    [HttpGet("Propiedades")]
    public async Task<IActionResult> Propiedades(
        string? operacion, string? tipo, string? zona, decimal? precioMin, decimal? precioMax,
        int? habitaciones, string? orden, int pagina = 1, int tamanio = 12)
    {
        pagina = Math.Max(1, pagina);
        tamanio = Math.Clamp(tamanio, 1, TamanioMaximo);

        var Consulta = Contexto.Propiedades.AsNoTracking().Where(p => EstadosVisibles.Contains(p.Estado));

        if (!string.IsNullOrWhiteSpace(operacion)) Consulta = Consulta.Where(p => p.TipoOperacion == operacion);
        if (!string.IsNullOrWhiteSpace(tipo)) Consulta = Consulta.Where(p => p.Tipo == tipo);
        if (!string.IsNullOrWhiteSpace(zona)) Consulta = Consulta.Where(p => p.Zona == zona);
        if (precioMin is not null) Consulta = Consulta.Where(p => p.Precio >= precioMin);
        if (precioMax is not null) Consulta = Consulta.Where(p => p.Precio <= precioMax);
        if (habitaciones is not null) Consulta = Consulta.Where(p => p.Habitaciones >= habitaciones);

        // Las destacadas (planes pagos) siempre primero; despues el orden elegido
        var Ordenada = orden switch
        {
            "precio_asc" => Consulta.OrderByDescending(p => p.Destacada).ThenBy(p => p.Precio),
            "precio_desc" => Consulta.OrderByDescending(p => p.Destacada).ThenByDescending(p => p.Precio),
            _ => Consulta.OrderByDescending(p => p.Destacada).ThenByDescending(p => p.FechaPublicacion)
        };

        var Resultado = new PaginaDTO<PropiedadPublicaDTO>
        {
            Total = await Consulta.CountAsync(),
            Pagina = pagina,
            TamanioPagina = tamanio,
            Elementos = await Proyectar(Ordenada.Skip((pagina - 1) * tamanio).Take(tamanio)).ToListAsync()
        };
        return Ok(new ResponseAPI<PaginaDTO<PropiedadPublicaDTO>> { EsCorrecto = true, Valor = Resultado });
    }

    [HttpGet("Propiedades/{id:int}")]
    public async Task<IActionResult> Propiedad(int id)
    {
        var Propiedad = await Proyectar(Contexto.Propiedades.AsNoTracking()
                .Where(p => p.Id == id && EstadosVisibles.Contains(p.Estado)))
            .FirstOrDefaultAsync();

        if (Propiedad is null)
            return NotFound(new ResponseAPI<PropiedadPublicaDTO> { EsCorrecto = false, Mensaje = "Propiedad no encontrada" });

        return Ok(new ResponseAPI<PropiedadPublicaDTO> { EsCorrecto = true, Valor = Propiedad });
    }

    // Valores para llenar los filtros del buscador
    [HttpGet("Filtros")]
    public async Task<IActionResult> Filtros()
    {
        var Visibles = Contexto.Propiedades.AsNoTracking().Where(p => EstadosVisibles.Contains(p.Estado));
        var Valor = new Dictionary<string, List<string>>
        {
            ["zonas"] = await Visibles.Select(p => p.Zona).Distinct().OrderBy(z => z).ToListAsync(),
            ["tipos"] = await Visibles.Select(p => p.Tipo).Distinct().OrderBy(t => t).ToListAsync()
        };
        return Ok(new ResponseAPI<Dictionary<string, List<string>>> { EsCorrecto = true, Valor = Valor });
    }

    [HttpGet("Planes")]
    public async Task<IActionResult> Planes()
    {
        var Planes = await Contexto.Planes.AsNoTracking()
            .Where(p => p.Activo)
            .OrderBy(p => p.PrecioMensualBs)
            .Select(p => new PlanDTO
            {
                Id = p.Id,
                Nombre = p.Nombre,
                Descripcion = p.Descripcion,
                PrecioMensualBs = p.PrecioMensualBs,
                MaxPublicaciones = p.MaxPublicaciones,
                MaxDestacadas = p.MaxDestacadas
            })
            .ToListAsync();
        return Ok(new ResponseAPI<List<PlanDTO>> { EsCorrecto = true, Valor = Planes });
    }

    // Formulario de contacto o pedido de visita. Limitado por IP para evitar spam (ver Program.cs).
    [HttpPost("Consultas")]
    [EnableRateLimiting(Seguridad.PoliticaConsultas)]
    public async Task<IActionResult> NuevaConsulta([FromBody] ConsultaNuevaDTO Datos)
    {
        var Errores = new List<ValidationResult>();
        if (!Validator.TryValidateObject(Datos, new ValidationContext(Datos), Errores, validateAllProperties: true))
            return BadRequest(Error(Errores[0].ErrorMessage ?? "Datos inválidos"));

        if (!Datos.AceptaPrivacidad)
            return BadRequest(Error("Debe aceptar la política de privacidad para enviar la consulta"));

        if (Datos.Tipo == "Visita")
        {
            if (Datos.FechaPreferida is null)
                return BadRequest(Error("Indique la fecha preferida para la visita"));
            if (Datos.FechaPreferida < DateTime.Now)
                return BadRequest(Error("La fecha de la visita no puede estar en el pasado"));
        }

        var Existe = await Contexto.Propiedades.AnyAsync(p => p.Id == Datos.IdPropiedad && EstadosVisibles.Contains(p.Estado));
        if (!Existe)
            return NotFound(Error("La propiedad ya no está publicada"));

        try
        {
            Contexto.Consultas.Add(new Consulta
            {
                IdPropiedad = Datos.IdPropiedad,
                Tipo = Datos.Tipo,
                Nombre = Datos.Nombre.Trim(),
                Telefono = Datos.Telefono.Trim(),
                Email = string.IsNullOrWhiteSpace(Datos.Email) ? null : Datos.Email.Trim(),
                Mensaje = string.IsNullOrWhiteSpace(Datos.Mensaje) ? null : Datos.Mensaje.Trim(),
                FechaPreferida = Datos.Tipo == "Visita" ? Datos.FechaPreferida : null,
                AceptaPrivacidad = true,
                Estado = "Nueva",
                FechaCreacion = DateTime.Now
            });
            await Contexto.SaveChangesAsync();
        }
        catch (Exception ex)
        {
            Log.LogError(ex, "No se pudo guardar la consulta publica");
            return StatusCode(StatusCodes.Status500InternalServerError, Error("No se pudo enviar la consulta. Intente más tarde."));
        }

        return Ok(new ResponseAPI<int> { EsCorrecto = true, Mensaje = "Consulta enviada. El anunciante se comunicará con usted." });
    }

    private static ResponseAPI<int> Error(string Mensaje) => new() { EsCorrecto = false, Mensaje = Mensaje };

    private static IQueryable<PropiedadPublicaDTO> Proyectar(IQueryable<Propiedad> Origen) =>
        Origen.Select(p => new PropiedadPublicaDTO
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
            FechaPublicacion = p.FechaPublicacion,
            Anunciante = p.IdTrabajadorNavigation.Nombre + " " + p.IdTrabajadorNavigation.Apellido
        });
}
