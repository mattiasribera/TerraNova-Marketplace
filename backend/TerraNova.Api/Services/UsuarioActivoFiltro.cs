using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.EntityFrameworkCore;
using TerraNova.Api.Models;
using TerraNova.Shared;

namespace TerraNova.Api.Services
{
    // Un token JWT sigue siendo valido hasta que vence (12 h). Si el admin SUSPENDE una cuenta,
    // este filtro corta el acceso en la siguiente peticion: revisa que el usuario siga activo.
    public class UsuarioActivoFiltro : IAsyncAuthorizationFilter
    {
        public async Task OnAuthorizationAsync(AuthorizationFilterContext Contexto)
        {
            var Usuario = Contexto.HttpContext.User;
            if (Usuario.Identity?.IsAuthenticated != true) return;
            if (!int.TryParse(Usuario.FindFirstValue(ClaimTypes.NameIdentifier), out var Id)) return;

            var Bd = Contexto.HttpContext.RequestServices.GetRequiredService<TerraNovaDbContext>();
            var Activo = await Bd.Usuarios.AsNoTracking().AnyAsync(u => u.Id == Id && u.Activo);
            if (!Activo)
                Contexto.Result = new ObjectResult(new ResponseAPI<int> { EsCorrecto = false, Mensaje = "Su cuenta está suspendida o fue dada de baja." })
                    { StatusCode = StatusCodes.Status401Unauthorized };
        }
    }
}
