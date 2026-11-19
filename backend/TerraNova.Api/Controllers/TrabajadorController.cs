using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TerraNova.Api.Models;
using TerraNova.Api.Services;
using TerraNova.Shared;
using Microsoft.EntityFrameworkCore;

namespace TerraNova.Api.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize(Roles = Permisos.RolesInternos)]
    public class TrabajadorController : ControllerBase
    {
        private readonly TerraNovaDbContext Contexto;

        private readonly ServicioImagenes Imagenes;

        public TrabajadorController(TerraNovaDbContext contexto, ServicioImagenes imagenes)
        {
            Contexto = contexto;
            Imagenes = imagenes;
        }

        [HttpGet]
        [Route("Lista")]
        public async Task<IActionResult> Lista()
        {
            var RespuestaApi = new ResponseAPI<List<TrabajadorDTO>>();
            var ListaTrabajadores = new List<TrabajadorDTO>();
            try
            {
                foreach (var Trabajador in await Contexto.Trabajadores.ToListAsync())
                {
                    ListaTrabajadores.Add(new TrabajadorDTO
                    {
                        Id = Trabajador.Id,
                        Nombre = Trabajador.Nombre,
                        Apellido = Trabajador.Apellido,
                        Ci = Trabajador.Ci,
                        Cargo = Trabajador.Cargo,
                        Telefono = Trabajador.Telefono,
                        Email = Trabajador.Email,
                        PorcentajeComision = Trabajador.PorcentajeComision,
                        FechaContratacion = Trabajador.FechaContratacion.ToDateTime(TimeOnly.MinValue),
                        FotoUrl = Trabajador.FotoUrl,
                        FechaNacimiento = Trabajador.FechaNacimiento?.ToDateTime(TimeOnly.MinValue),
                        Activo = Trabajador.Activo
                    });
                }
                RespuestaApi.EsCorrecto = true;
                RespuestaApi.Valor = ListaTrabajadores;
                RespuestaApi.Mensaje = "Lista de Trabajadores Preparada";
            }
            catch (Exception ex)
            {
                RespuestaApi.EsCorrecto = false;
                RespuestaApi.Mensaje = $"{ex.Message} | {ex.InnerException?.Message}";
            }
            return Ok(RespuestaApi);
        }

        [HttpGet]
        [Route("Activos")]
        public async Task<IActionResult> Activos()
        {
            var RespuestaApi = new ResponseAPI<List<TrabajadorDTO>>();
            var ListaTrabajadores = new List<TrabajadorDTO>();
            try
            {
                var trabajadores = await Contexto.Trabajadores
                    .Where(t => t.Activo)
                    .ToListAsync();

                foreach (var Trabajador in trabajadores)
                {
                    ListaTrabajadores.Add(new TrabajadorDTO
                    {
                        Id = Trabajador.Id,
                        Nombre = Trabajador.Nombre,
                        Apellido = Trabajador.Apellido,
                        Ci = Trabajador.Ci,
                        Cargo = Trabajador.Cargo,
                        Telefono = Trabajador.Telefono,
                        Email = Trabajador.Email,
                        PorcentajeComision = Trabajador.PorcentajeComision,
                        FechaContratacion = Trabajador.FechaContratacion.ToDateTime(TimeOnly.MinValue),
                        FotoUrl = Trabajador.FotoUrl,
                        FechaNacimiento = Trabajador.FechaNacimiento?.ToDateTime(TimeOnly.MinValue),
                        Activo = Trabajador.Activo
                    });
                }
                RespuestaApi.EsCorrecto = true;
                RespuestaApi.Valor = ListaTrabajadores;
                RespuestaApi.Mensaje = "Trabajadores activos preparados";
            }
            catch (Exception ex)
            {
                RespuestaApi.EsCorrecto = false;
                RespuestaApi.Mensaje = $"{ex.Message} | {ex.InnerException?.Message}";
            }
            return Ok(RespuestaApi);
        }

        [HttpPost]
        [Route("Guardar")]
        public async Task<IActionResult> Guardar(TrabajadorDTO ObjTrabajador)
        {
            if (!User.EsAdmin()) return this.Prohibido("Solo un administrador puede registrar trabajadores");

            var RespuestaAPI = new ResponseAPI<int>();
            try
            {
                if (ServicioImagenes.EsBase64(ObjTrabajador.FotoUrl))
                    throw new InvalidOperationException("Las imágenes ya no se guardan en base64: súbala con api/Imagen/Subir y envíe la ruta");
                var DatosTrabajador = new Trabajador
                {
                    Nombre = ObjTrabajador.Nombre,
                    Apellido = ObjTrabajador.Apellido,
                    Ci = ObjTrabajador.Ci,
                    Cargo = ObjTrabajador.Cargo,
                    Telefono = ObjTrabajador.Telefono,
                    Email = ObjTrabajador.Email,
                    PorcentajeComision = ObjTrabajador.PorcentajeComision,
                    FechaContratacion = DateOnly.FromDateTime(ObjTrabajador.FechaContratacion),
                    FotoUrl = ObjTrabajador.FotoUrl,
                    FechaNacimiento = ObjTrabajador.FechaNacimiento.HasValue ? DateOnly.FromDateTime(ObjTrabajador.FechaNacimiento.Value) : null,
                    Activo = ObjTrabajador.Activo
                };
                Contexto.Trabajadores.Add(DatosTrabajador);
                await Contexto.SaveChangesAsync();
                if (DatosTrabajador.Id != 0)
                {
                    RespuestaAPI.EsCorrecto = true;
                    RespuestaAPI.Valor = DatosTrabajador.Id;
                    RespuestaAPI.Mensaje = "Datos guardados correctamente";
                }
                else
                {
                    RespuestaAPI.EsCorrecto = false;
                    RespuestaAPI.Mensaje = "Datos no guardados";
                }
            }
            catch (Exception ex)
            {
                RespuestaAPI.EsCorrecto = false;
                RespuestaAPI.Mensaje = $"{ex.Message} | {ex.InnerException?.Message}";
            }
            return Ok(RespuestaAPI);
        }

        [HttpDelete]
        [Route("Eliminar/{Cod}")]
        public async Task<IActionResult> Eliminar(int Cod)
        {
            if (!User.EsAdmin()) return this.Prohibido("Solo un administrador puede dar de baja trabajadores");

            // Baja lógica (igual que en la versión anterior en memoria):
            // se marca Activo = false en vez de borrar físicamente el registro,
            // porque puede tener Propiedades, Ventas o Visitas asociadas.
            var RespuestaApi = new ResponseAPI<int>();
            try
            {
                var TrabajadorEliminar = await Contexto.Trabajadores.FirstOrDefaultAsync(t => t.Id == Cod);
                if (TrabajadorEliminar != null)
                {
                    TrabajadorEliminar.Activo = false;
                    await Contexto.SaveChangesAsync();
                    RespuestaApi.EsCorrecto = true;
                    RespuestaApi.Mensaje = "Trabajador dado de baja";
                }
                else
                {
                    RespuestaApi.EsCorrecto = false;
                    RespuestaApi.Mensaje = "Trabajador no encontrado";
                }
            }
            catch (Exception ex)
            {
                RespuestaApi.EsCorrecto = false;
                RespuestaApi.Mensaje = $"{ex.Message} | {ex.InnerException?.Message}";
            }
            return Ok(RespuestaApi);
        }

        [HttpGet]
        [Route("Buscar/{Cod}")]
        public async Task<IActionResult> Buscar(int Cod)
        {
            var RespuestaApi = new ResponseAPI<TrabajadorDTO>();
            var TrabajadorBuscado = new TrabajadorDTO();
            try
            {
                var TrabajadorBd = await Contexto.Trabajadores.FirstOrDefaultAsync(t => t.Id == Cod);
                if (TrabajadorBd != null)
                {
                    TrabajadorBuscado.Id = TrabajadorBd.Id;
                    TrabajadorBuscado.Nombre = TrabajadorBd.Nombre;
                    TrabajadorBuscado.Apellido = TrabajadorBd.Apellido;
                    TrabajadorBuscado.Ci = TrabajadorBd.Ci;
                    TrabajadorBuscado.Cargo = TrabajadorBd.Cargo;
                    TrabajadorBuscado.Telefono = TrabajadorBd.Telefono;
                    TrabajadorBuscado.Email = TrabajadorBd.Email;
                    TrabajadorBuscado.PorcentajeComision = TrabajadorBd.PorcentajeComision;
                    TrabajadorBuscado.FechaContratacion = TrabajadorBd.FechaContratacion.ToDateTime(TimeOnly.MinValue);
                    TrabajadorBuscado.FotoUrl = TrabajadorBd.FotoUrl;
                    TrabajadorBuscado.FechaNacimiento = TrabajadorBd.FechaNacimiento?.ToDateTime(TimeOnly.MinValue);
                    TrabajadorBuscado.Activo = TrabajadorBd.Activo;

                    RespuestaApi.EsCorrecto = true;
                    RespuestaApi.Valor = TrabajadorBuscado;
                }
                else
                {
                    RespuestaApi.EsCorrecto = false;
                    RespuestaApi.Mensaje = "Trabajador No Encontrado";
                }
            }
            catch (Exception ex)
            {
                RespuestaApi.EsCorrecto = false;
                RespuestaApi.Mensaje = $"{ex.Message} | {ex.InnerException?.Message}";
            }
            return Ok(RespuestaApi);
        }

        [HttpPut]
        [Route("Modificar/{Cod}")]
        public async Task<IActionResult> Modificar(TrabajadorDTO NuevosDatos, int Cod)
        {
            if (!User.EsAdmin())
            {
                if (User.IdTrabajador() != Cod) return this.Prohibido("Solo puede modificar su propio perfil");
                // Un agente no puede cambiarse la comision, el cargo ni el estado
                var Actual = await Contexto.Trabajadores.AsNoTracking().FirstOrDefaultAsync(t => t.Id == Cod);
                if (Actual != null)
                {
                    NuevosDatos.PorcentajeComision = Actual.PorcentajeComision;
                    NuevosDatos.Cargo = Actual.Cargo;
                    NuevosDatos.Activo = Actual.Activo;
                }
            }

            var RespuestaApi = new ResponseAPI<int>();
            try
            {
                if (ServicioImagenes.EsBase64(NuevosDatos.FotoUrl))
                    throw new InvalidOperationException("Las imágenes ya no se guardan en base64: súbala con api/Imagen/Subir y envíe la ruta");
                var TrabajadorBd = await Contexto.Trabajadores.FirstOrDefaultAsync(t => t.Id == Cod);

                if (TrabajadorBd != null)
                {
                    TrabajadorBd.Nombre = NuevosDatos.Nombre;
                    TrabajadorBd.Apellido = NuevosDatos.Apellido;
                    TrabajadorBd.Ci = NuevosDatos.Ci;
                    TrabajadorBd.Cargo = NuevosDatos.Cargo;
                    TrabajadorBd.Telefono = NuevosDatos.Telefono;
                    TrabajadorBd.Email = NuevosDatos.Email;
                    TrabajadorBd.PorcentajeComision = NuevosDatos.PorcentajeComision;
                    TrabajadorBd.FechaContratacion = DateOnly.FromDateTime(NuevosDatos.FechaContratacion);
                    var FotoAnterior = TrabajadorBd.FotoUrl;
                    TrabajadorBd.FotoUrl = NuevosDatos.FotoUrl;
                    TrabajadorBd.FechaNacimiento = NuevosDatos.FechaNacimiento.HasValue ? DateOnly.FromDateTime(NuevosDatos.FechaNacimiento.Value) : null;
                    TrabajadorBd.Activo = NuevosDatos.Activo;

                    Contexto.Trabajadores.Update(TrabajadorBd);
                    await Contexto.SaveChangesAsync();
                    Imagenes.ReemplazarSiCambio(FotoAnterior, TrabajadorBd.FotoUrl);

                    RespuestaApi.EsCorrecto = true;
                    RespuestaApi.Valor = TrabajadorBd.Id;
                }
                else
                {
                    RespuestaApi.EsCorrecto = false;
                    RespuestaApi.Mensaje = "Trabajador no encontrado";
                }
            }
            catch (Exception ex)
            {
                RespuestaApi.EsCorrecto = false;
                RespuestaApi.Mensaje = $"{ex.Message} | {ex.InnerException?.Message}";
            }
            return Ok(RespuestaApi);
        }
    }
}