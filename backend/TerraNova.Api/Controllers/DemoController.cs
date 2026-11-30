using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TerraNova.Api.Models;
using TerraNova.Api.Services;
using TerraNova.Shared;

namespace TerraNova.Api.Controllers
{
    // Solo para desarrollo/presentacion: llena la base con datos de demostracion.
    // POST api/Demo/Generar   (desde Swagger: http://localhost:5150/swagger)
    [Route("api/[controller]")]
    [ApiController]
    [AllowAnonymous]
    public class DemoController : ControllerBase
    {
        private readonly TerraNovaDbContext Contexto;
        private readonly IWebHostEnvironment Entorno;
        private readonly IConfiguration Config;
        private readonly ServicioToken Tokens;

        public DemoController(TerraNovaDbContext contexto, IWebHostEnvironment entorno, IConfiguration config, ServicioToken tokens)
        {
            Contexto = contexto;
            Entorno = entorno;
            Config = config;
            Tokens = tokens;
        }

        // Demo publica: el login muestra los botones de entrada con un clic si esto devuelve demo = true.
        // Tambien sirve de ping liviano para despertar la API.
        [HttpGet]
        [Route("Config")]
        public IActionResult Configuracion() => Ok(new { demo = Demo.Habilitada(Config) });

        // POST api/Demo/Ingresar?rol=Anunciante|Agente|Admin -> sesion de la cuenta de demostracion de ese rol
        [HttpPost]
        [Route("Ingresar")]
        [Microsoft.AspNetCore.RateLimiting.EnableRateLimiting(Seguridad.PoliticaDemo)]
        public async Task<IActionResult> Ingresar(string rol)
        {
            if (!Demo.Habilitada(Config)) return NotFound();
            if (!Demo.UsuarioPorRol.TryGetValue(rol ?? "", out var NombreUsuario))
                return BadRequest(new ResponseAPI<UsuarioDTO> { Mensaje = "Rol de demostración desconocido" });

            var Usuario = await Contexto.Usuarios.FirstOrDefaultAsync(U => U.NombreUsuario == NombreUsuario && U.Activo);
            if (Usuario is null)
                return NotFound(new ResponseAPI<UsuarioDTO> { Mensaje = "La cuenta de demostración no existe" });

            return Ok(new ResponseAPI<UsuarioDTO>
            {
                EsCorrecto = true,
                Mensaje = "Inicio de sesión exitoso",
                Valor = new UsuarioDTO
                {
                    Id = Usuario.Id,
                    NombreUsuario = Usuario.NombreUsuario,
                    Rol = Usuario.Rol,
                    IdTrabajador = Usuario.IdTrabajador,
                    Activo = Usuario.Activo,
                    Token = Tokens.Generar(Usuario)
                }
            });
        }

        [HttpPost]
        [Route("Generar")]
        public IActionResult Generar(bool completarFotos = true)
        {
            var Respuesta = new ResponseAPI<GeneradorDemo.Resumen>();
            if (!Entorno.IsDevelopment())
            {
                Respuesta.Mensaje = "Solo disponible en desarrollo";
                return Ok(Respuesta);
            }
            try
            {
                Respuesta.Valor = GeneradorDemo.Generar(Contexto, completarFotos);
                Respuesta.EsCorrecto = true;
                Respuesta.Mensaje = Respuesta.Valor.YaExistia
                    ? "Los datos de demostración ya estaban cargados"
                    : $"Datos generados. Usuarios agente: contraseña {GeneradorDemo.ClaveAgentes}";
            }
            catch (Exception ex)
            {
                Respuesta.Mensaje = $"{ex.Message} | {ex.InnerException?.Message}";
            }
            return Ok(Respuesta);
        }
    }
}
