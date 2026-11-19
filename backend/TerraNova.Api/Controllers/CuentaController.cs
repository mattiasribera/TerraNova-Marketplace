using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using TerraNova.Api.Models;
using TerraNova.Api.Services;
using TerraNova.Shared;

namespace TerraNova.Api.Controllers;

// Cuenta del anunciante: registro publico y su perfil (verificacion + plan + uso)
[Route("api/[controller]")]
[ApiController]
[Authorize(Roles = Permisos.RolAnunciante)]
public class CuentaController : ControllerBase
{
    private readonly TerraNovaDbContext Contexto;
    private readonly ServicioPlanes Planes;
    private readonly ServicioToken Tokens;
    private readonly ServicioVerificacion Verificacion;

    public CuentaController(TerraNovaDbContext contexto, ServicioPlanes planes, ServicioToken tokens, ServicioVerificacion verificacion)
    {
        Verificacion = verificacion;
        Contexto = contexto;
        Planes = planes;
        Tokens = tokens;
    }

    // Crea el Trabajador (Cargo "Anunciante", sin verificar) y su Usuario (rol "Anunciante").
    // Devuelve el token para entrar directo al panel.
    [HttpPost("Registro")]
    [AllowAnonymous]
    [EnableRateLimiting(Seguridad.PoliticaRegistro)]
    public async Task<IActionResult> Registro([FromBody] RegistroAnuncianteDTO Datos)
    {
        if (Validacion.PrimerError(Datos) is { } Error) return BadRequest(Fallo(Error));
        if (!Datos.AceptaTerminos)
            return BadRequest(Fallo("Debe aceptar los términos y declarar que es dueño o está autorizado a publicar"));

        var Email = Datos.Email.Trim().ToLowerInvariant();
        var Ci = Datos.Ci.Trim().ToUpperInvariant();
        if (await Contexto.Usuarios.AnyAsync(u => u.NombreUsuario == Datos.NombreUsuario))
            return Conflict(Fallo("Ese nombre de usuario ya está en uso"));
        if (await Contexto.Trabajadores.AnyAsync(t => t.Email == Email))
            return Conflict(Fallo("Ya existe una cuenta con ese email"));
        if (await Contexto.Trabajadores.AnyAsync(t => t.Ci == Ci))
            return Conflict(Fallo("Ya existe una cuenta con ese CI"));

        var Anunciante = new Trabajador
        {
            Nombre = Datos.Nombre.Trim(),
            Apellido = Datos.Apellido.Trim(),
            Ci = Ci,
            Nit = string.IsNullOrWhiteSpace(Datos.Nit) ? null : Datos.Nit.Trim(),
            Cargo = Permisos.CargoAnunciante,
            Telefono = Datos.Telefono.Trim(),
            Email = Email,
            PorcentajeComision = 0,
            FechaContratacion = DateOnly.FromDateTime(DateTime.Now),
            Activo = true,
            Verificado = false
        };
        var Usuario = new Usuario
        {
            NombreUsuario = Datos.NombreUsuario,
            ContraseñaHash = BCrypt.Net.BCrypt.HashPassword(Datos.Contrasena),
            Rol = Permisos.RolAnunciante,
            Activo = true,
            IdTrabajadorNavigation = Anunciante
        };
        Contexto.Usuarios.Add(Usuario);
        await Contexto.SaveChangesAsync();
        Verificacion.Registrar(Anunciante.Id, Usuario.NombreUsuario, "Cuenta creada", "Registro público con aceptación de términos");
        await Contexto.SaveChangesAsync();

        return Ok(new ResponseAPI<UsuarioDTO>
        {
            EsCorrecto = true,
            Mensaje = "Cuenta creada. Un administrador verificará sus datos antes de que sus avisos se publiquen.",
            Valor = new UsuarioDTO
            {
                Id = Usuario.Id,
                NombreUsuario = Usuario.NombreUsuario,
                Rol = Usuario.Rol,
                IdTrabajador = Anunciante.Id,
                Activo = true,
                Token = Tokens.Generar(Usuario)
            }
        });
    }

    [HttpGet("Perfil")]
    public async Task<IActionResult> Perfil()
    {
        var Id = User.IdTrabajador();
        var T = await Contexto.Trabajadores.AsNoTracking().FirstOrDefaultAsync(t => t.Id == Id);
        if (T is null) return NotFound(Fallo("Cuenta no encontrada"));

        var (Plan, Vence) = await Planes.PlanVigente(T.Id);
        var (Publicaciones, Destacadas) = await Planes.Uso(T.Id);
        var Perfil = new PerfilAnuncianteDTO
        {
            Nombre = T.Nombre,
            Apellido = T.Apellido,
            Ci = T.Ci,
            Nit = T.Nit,
            Telefono = T.Telefono,
            Email = T.Email,
            Verificado = T.Verificado,
            ObservacionVerificacion = T.ObservacionVerificacion,
            Plan = ServicioPlanes.ADto(Plan),
            PlanVence = Vence,
            PublicacionesUsadas = Publicaciones,
            DestacadasUsadas = Destacadas,
            TieneSolicitudPendiente = await Contexto.Suscripciones.AnyAsync(s => s.IdTrabajador == T.Id && s.Estado == Suscripcion.Pendiente)
        };
        return Ok(new ResponseAPI<PerfilAnuncianteDTO> { EsCorrecto = true, Valor = Perfil });
    }

    // Estado del procedimiento de verificacion visto por el propio anunciante.
    // Las notas internas solo se muestran si el paso esta Observado (para que sepa que corregir).
    [HttpGet("Verificacion")]
    public async Task<IActionResult> MiVerificacion()
    {
        var Id = User.IdTrabajador();
        var T = await Contexto.Trabajadores.AsNoTracking().FirstOrDefaultAsync(t => t.Id == Id);
        if (T is null) return NotFound(Fallo("Cuenta no encontrada"));

        var Pasos = await Verificacion.CalcularPasos(T);
        foreach (var Paso in Pasos)
        {
            Paso.RevisadoPor = null;
            if (Paso.Estado != ServicioVerificacion.Observado) Paso.Nota = null;
        }
        var Dto = new MiVerificacionDTO
        {
            Verificado = T.Verificado,
            ObservacionVerificacion = T.ObservacionVerificacion,
            Pasos = Pasos,
            DocumentosCuenta = await DocumentoController.Proyectar(Contexto.Documentos.Where(d => d.IdTrabajador == T.Id && d.IdPropiedad == null)).ToListAsync()
        };
        return Ok(new ResponseAPI<MiVerificacionDTO> { EsCorrecto = true, Valor = Dto });
    }

    [HttpPut("Perfil")]
    public async Task<IActionResult> ModificarPerfil([FromBody] ModificarPerfilDTO Datos)
    {
        if (Validacion.PrimerError(Datos) is { } Error) return BadRequest(Fallo(Error));

        var Id = User.IdTrabajador();
        var T = await Contexto.Trabajadores.FirstOrDefaultAsync(t => t.Id == Id);
        if (T is null) return NotFound(Fallo("Cuenta no encontrada"));

        var NuevoNit = string.IsNullOrWhiteSpace(Datos.Nit) ? null : Datos.Nit.Trim();
        var Mensaje = "Datos actualizados";
        // Cambiar el NIT de una cuenta verificada obliga a verificarla de nuevo
        if (NuevoNit != T.Nit && T.Verificado)
        {
            T.Verificado = false;
            T.FechaVerificacion = null;
            Verificacion.Registrar(T.Id, T.Email, "NIT modificado", "La cuenta vuelve a revisión");
            Mensaje = "Datos actualizados. Como cambió el NIT, la cuenta vuelve a revisión.";
        }
        if (NuevoNit != T.Nit)
            Contexto.VerificacionPasos.RemoveRange(Contexto.VerificacionPasos.Where(p => p.IdTrabajador == T.Id && p.Codigo == ServicioVerificacion.Nit));
        T.Telefono = Datos.Telefono.Trim();
        T.Nit = NuevoNit;
        await Contexto.SaveChangesAsync();
        return Ok(new ResponseAPI<int> { EsCorrecto = true, Mensaje = Mensaje });
    }

    private static ResponseAPI<int> Fallo(string Mensaje) => new() { EsCorrecto = false, Mensaje = Mensaje };
}
