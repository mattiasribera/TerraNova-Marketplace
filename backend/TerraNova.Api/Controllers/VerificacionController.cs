using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TerraNova.Api.Models;
using TerraNova.Api.Services;
using TerraNova.Shared;

namespace TerraNova.Api.Controllers;

// Procedimiento de verificacion de anunciantes (ver ServicioVerificacion para los pasos).
// La cuenta solo se puede aprobar cuando TODOS los pasos obligatorios estan cumplidos.
[Route("api/[controller]")]
[ApiController]
[Authorize(Roles = Permisos.RolAdmin)]
public class VerificacionController : ControllerBase
{
    private readonly TerraNovaDbContext Contexto;
    private readonly ServicioVerificacion Verificacion;

    public VerificacionController(TerraNovaDbContext contexto, ServicioVerificacion verificacion)
    {
        Contexto = contexto;
        Verificacion = verificacion;
    }

    private string Usuario => User.FindFirstValue(ClaimTypes.Name) ?? "admin";

    [HttpGet("Pendientes")]
    public async Task<IActionResult> Pendientes()
    {
        var Anunciantes = await Contexto.Trabajadores.AsNoTracking()
            .Where(t => t.Cargo == Permisos.CargoAnunciante && !t.Verificado && t.Activo)
            .OrderBy(t => t.FechaContratacion)
            .ToListAsync();

        var Lista = new List<AnunciantePendienteDTO>();
        foreach (var T in Anunciantes)
        {
            var Pasos = await Verificacion.CalcularPasos(T);
            Lista.Add(new AnunciantePendienteDTO
            {
                IdTrabajador = T.Id,
                NombreCompleto = T.Nombre + " " + T.Apellido,
                Ci = T.Ci,
                Nit = T.Nit,
                Telefono = T.Telefono,
                Email = T.Email,
                FechaRegistro = T.FechaContratacion,
                Propiedades = await Contexto.Propiedades.CountAsync(p => p.IdTrabajador == T.Id),
                ObservacionVerificacion = T.ObservacionVerificacion,
                PasosObligatorios = Pasos.Count(p => p.Obligatorio),
                PasosCumplidos = Pasos.Count(p => p.Obligatorio && p.Estado == ServicioVerificacion.Cumplido)
            });
        }
        return Ok(new ResponseAPI<List<AnunciantePendienteDTO>> { EsCorrecto = true, Valor = Lista });
    }

    [HttpGet("{idTrabajador:int}")]
    public async Task<IActionResult> Procedimiento(int idTrabajador)
    {
        var T = await Buscar(idTrabajador, Rastrear: false);
        if (T is null) return NotFound(Fallo("Anunciante no encontrado"));

        var Pasos = await Verificacion.CalcularPasos(T);
        var Faltantes = ServicioVerificacion.Faltantes(Pasos);
        var Dto = new ProcedimientoVerificacionDTO
        {
            IdTrabajador = T.Id,
            NombreCompleto = T.Nombre + " " + T.Apellido,
            Ci = T.Ci,
            Nit = T.Nit,
            Telefono = T.Telefono,
            Email = T.Email,
            Verificado = T.Verificado,
            Activo = T.Activo,
            ObservacionVerificacion = T.ObservacionVerificacion,
            Pasos = Pasos,
            Faltantes = Faltantes,
            PuedeAprobar = Faltantes.Count == 0 && T.Activo && !T.Verificado,
            DocumentosCuenta = await DocumentoController.Proyectar(Contexto.Documentos.Where(d => d.IdTrabajador == T.Id && d.IdPropiedad == null)).ToListAsync(),
            Eventos = await Contexto.VerificacionEventos.AsNoTracking()
                .Where(e => e.IdTrabajador == T.Id)
                .OrderByDescending(e => e.Fecha).ThenByDescending(e => e.Id)
                .Select(e => new EventoVerificacionDTO { Fecha = e.Fecha, Usuario = e.Usuario, Accion = e.Accion, Detalle = e.Detalle })
                .ToListAsync()
        };
        return Ok(new ResponseAPI<ProcedimientoVerificacionDTO> { EsCorrecto = true, Valor = Dto });
    }

    // Solo pasos MANUALES (CONTACTO, NIT). Los automaticos dependen de los documentos aprobados.
    [HttpPut("{idTrabajador:int}/Pasos/{codigo}")]
    public async Task<IActionResult> CambiarPaso(int idTrabajador, string codigo, [FromBody] CambioPasoDTO Datos)
    {
        if (Validacion.PrimerError(Datos) is { } Error) return BadRequest(Fallo(Error));
        if (!ServicioVerificacion.PasosManuales.Contains(codigo))
            return BadRequest(Fallo("Ese paso es automático: se cumple al aprobar los documentos correspondientes"));
        if (Datos.Estado == ServicioVerificacion.Observado && string.IsNullOrWhiteSpace(Datos.Nota))
            return BadRequest(Fallo("Indique qué se observó"));

        var T = await Buscar(idTrabajador, Rastrear: false);
        if (T is null) return NotFound(Fallo("Anunciante no encontrado"));
        if (codigo == ServicioVerificacion.Nit && string.IsNullOrWhiteSpace(T.Nit))
            return BadRequest(Fallo("El anunciante no informó NIT: el paso no aplica"));

        var Paso = await Contexto.VerificacionPasos.FirstOrDefaultAsync(p => p.IdTrabajador == idTrabajador && p.Codigo == codigo);
        if (Paso is null)
        {
            Paso = new VerificacionPaso { IdTrabajador = idTrabajador, Codigo = codigo };
            Contexto.VerificacionPasos.Add(Paso);
        }
        Paso.Estado = Datos.Estado;
        Paso.Nota = string.IsNullOrWhiteSpace(Datos.Nota) ? null : Datos.Nota.Trim();
        Paso.RevisadoPor = Usuario;
        Paso.Fecha = DateTime.Now;
        Verificacion.Registrar(idTrabajador, Usuario, $"Paso {codigo}: {Datos.Estado}", Paso.Nota);
        await Contexto.SaveChangesAsync();
        return Ok(new ResponseAPI<int> { EsCorrecto = true, Valor = idTrabajador, Mensaje = "Paso actualizado" });
    }

    [HttpPut("Aprobar/{idTrabajador:int}")]
    public async Task<IActionResult> Aprobar(int idTrabajador)
    {
        var T = await Buscar(idTrabajador, Rastrear: true);
        if (T is null) return NotFound(Fallo("Anunciante no encontrado"));
        if (!T.Activo) return BadRequest(Fallo("La cuenta está suspendida"));

        var Faltantes = ServicioVerificacion.Faltantes(await Verificacion.CalcularPasos(T));
        if (Faltantes.Count > 0)
            return BadRequest(Fallo("No se puede verificar: faltan " + string.Join(", ", Faltantes)));

        T.Verificado = true;
        T.FechaVerificacion = DateTime.Now;
        T.ObservacionVerificacion = null;
        Verificacion.Registrar(idTrabajador, Usuario, "Cuenta verificada", "Todos los pasos obligatorios cumplidos");
        await Contexto.SaveChangesAsync();
        return Ok(new ResponseAPI<int> { EsCorrecto = true, Valor = idTrabajador, Mensaje = "Anunciante verificado: sus avisos ya son públicos" });
    }

    // Deja la cuenta sin verificar con el motivo, para que el anunciante corrija sus datos
    [HttpPut("Observar/{idTrabajador:int}")]
    public async Task<IActionResult> Observar(int idTrabajador, [FromBody] MotivoDTO Datos)
    {
        if (Validacion.PrimerError(Datos) is { } Error) return BadRequest(Fallo(Error));
        var T = await Buscar(idTrabajador, Rastrear: true);
        if (T is null) return NotFound(Fallo("Anunciante no encontrado"));
        T.Verificado = false;
        T.FechaVerificacion = null;
        T.ObservacionVerificacion = Datos.Motivo.Trim();
        Verificacion.Registrar(idTrabajador, Usuario, "Cuenta observada", T.ObservacionVerificacion);
        await Contexto.SaveChangesAsync();
        return Ok(new ResponseAPI<int> { EsCorrecto = true, Valor = idTrabajador, Mensaje = "Observación enviada al anunciante" });
    }

    private Task<Trabajador?> Buscar(int Id, bool Rastrear)
    {
        var Consulta = Contexto.Trabajadores.Where(t => t.Id == Id && t.Cargo == Permisos.CargoAnunciante);
        return (Rastrear ? Consulta : Consulta.AsNoTracking()).FirstOrDefaultAsync();
    }

    private static ResponseAPI<int> Fallo(string Mensaje) => new() { EsCorrecto = false, Mensaje = Mensaje };
}
