using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TerraNova.Api.Models;
using TerraNova.Api.Services;
using TerraNova.Shared;
using Microsoft.EntityFrameworkCore;

namespace TerraNova.Api.Controllers;

    [Route("api/[controller]")]
    [ApiController]
    [Authorize(Roles = Permisos.RolesInternos)]
    public class PropiedadController : ControllerBase
    {
        private readonly TerraNovaDbContext Contexto;

        private readonly ServicioImagenes Imagenes;

        public PropiedadController(TerraNovaDbContext contexto, ServicioImagenes imagenes)
        {
            Contexto = contexto;
            Imagenes = imagenes;
        }

        [HttpGet]
        [Route("Lista")]
        public async Task<IActionResult> Lista()
        {
            var RespuestaApi = new ResponseAPI<List<PropiedadDTO>>();
            var ListaPropiedades = new List<PropiedadDTO>();
            try
            {
                var propiedades = await Contexto.Propiedades
                    .Include(p => p.IdTrabajadorNavigation)
                    .ToListAsync();

                foreach (var Propiedad in propiedades)
                {
                    ListaPropiedades.Add(new PropiedadDTO
                    {
                        Id = Propiedad.Id,
                        Titulo = Propiedad.Titulo,
                        Tipo = Propiedad.Tipo,
                        Direccion = Propiedad.Direccion,
                        Zona = Propiedad.Zona,
                        Precio = Propiedad.Precio,
                        AreaM2 = Propiedad.AreaM2,
                        Habitaciones = Propiedad.Habitaciones,
                        Banios = Propiedad.Banios,
                        Garajes = Propiedad.Garajes,
                        Estado = Propiedad.Estado,
                        TipoOperacion = Propiedad.TipoOperacion,
                        Descripcion = Propiedad.Descripcion,
                        ImagenUrl = Propiedad.ImagenUrl,
                        IdTrabajador = Propiedad.IdTrabajador,
                        FechaPublicacion = Propiedad.FechaPublicacion,
                        NombreTrabajador = Propiedad.IdTrabajadorNavigation.Nombre + " " + Propiedad.IdTrabajadorNavigation.Apellido,
                        Latitud = Propiedad.Latitud,
                        Longitud = Propiedad.Longitud
                    });
                }
                RespuestaApi.EsCorrecto = true;
                RespuestaApi.Valor = ListaPropiedades;
                RespuestaApi.Mensaje = "Lista de Propiedades Preparada";
            }
            catch (Exception ex)
            {
                RespuestaApi.EsCorrecto = false;
                RespuestaApi.Mensaje = $"{ex.Message} | {ex.InnerException?.Message}";
            }
            return Ok(RespuestaApi);
        }

        [HttpGet]
        [Route("Disponibles")]
        public async Task<IActionResult> Disponibles()
        {
            var RespuestaApi = new ResponseAPI<List<PropiedadDTO>>();
            var ListaPropiedades = new List<PropiedadDTO>();
            try
            {
                var propiedades = await Contexto.Propiedades
                    .Include(p => p.IdTrabajadorNavigation)
                    .Where(p => p.Estado == "Disponible")
                    .ToListAsync();

                foreach (var Propiedad in propiedades)
                {
                    ListaPropiedades.Add(new PropiedadDTO
                    {
                        Id = Propiedad.Id,
                        Titulo = Propiedad.Titulo,
                        Tipo = Propiedad.Tipo,
                        Direccion = Propiedad.Direccion,
                        Zona = Propiedad.Zona,
                        Precio = Propiedad.Precio,
                        AreaM2 = Propiedad.AreaM2,
                        Habitaciones = Propiedad.Habitaciones,
                        Banios = Propiedad.Banios,
                        Garajes = Propiedad.Garajes,
                        Estado = Propiedad.Estado,
                        TipoOperacion = Propiedad.TipoOperacion,
                        Descripcion = Propiedad.Descripcion,
                        ImagenUrl = Propiedad.ImagenUrl,
                        IdTrabajador = Propiedad.IdTrabajador,
                        FechaPublicacion = Propiedad.FechaPublicacion,
                        NombreTrabajador = Propiedad.IdTrabajadorNavigation.Nombre + " " + Propiedad.IdTrabajadorNavigation.Apellido,
                        Latitud = Propiedad.Latitud,
                        Longitud = Propiedad.Longitud
                    });
                }
                RespuestaApi.EsCorrecto = true;
                RespuestaApi.Valor = ListaPropiedades;
                RespuestaApi.Mensaje = "Propiedades disponibles preparadas";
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
            var RespuestaApi = new ResponseAPI<PropiedadDTO>();
            var PropiedadBuscada = new PropiedadDTO();
            try
            {
                var PropiedadBd = await Contexto.Propiedades
                    .Include(p => p.IdTrabajadorNavigation)
                    .FirstOrDefaultAsync(p => p.Id == Cod);

                if (PropiedadBd != null)
                {
                    PropiedadBuscada.Id = PropiedadBd.Id;
                    PropiedadBuscada.Titulo = PropiedadBd.Titulo;
                    PropiedadBuscada.Tipo = PropiedadBd.Tipo;
                    PropiedadBuscada.Direccion = PropiedadBd.Direccion;
                    PropiedadBuscada.Zona = PropiedadBd.Zona;
                    PropiedadBuscada.Precio = PropiedadBd.Precio;
                    PropiedadBuscada.AreaM2 = PropiedadBd.AreaM2;
                    PropiedadBuscada.Habitaciones = PropiedadBd.Habitaciones;
                    PropiedadBuscada.Banios = PropiedadBd.Banios;
                    PropiedadBuscada.Garajes = PropiedadBd.Garajes;
                    PropiedadBuscada.Estado = PropiedadBd.Estado;
                    PropiedadBuscada.TipoOperacion = PropiedadBd.TipoOperacion;
                    PropiedadBuscada.Descripcion = PropiedadBd.Descripcion;
                    PropiedadBuscada.ImagenUrl = PropiedadBd.ImagenUrl;
                    PropiedadBuscada.IdTrabajador = PropiedadBd.IdTrabajador;
                    PropiedadBuscada.FechaPublicacion = PropiedadBd.FechaPublicacion;
                    PropiedadBuscada.NombreTrabajador = PropiedadBd.IdTrabajadorNavigation.Nombre + " " + PropiedadBd.IdTrabajadorNavigation.Apellido;
                    PropiedadBuscada.Latitud = PropiedadBd.Latitud;
                    PropiedadBuscada.Longitud = PropiedadBd.Longitud;

                    RespuestaApi.EsCorrecto = true;
                    RespuestaApi.Valor = PropiedadBuscada;
                }
                else
                {
                    RespuestaApi.EsCorrecto = false;
                    RespuestaApi.Mensaje = "Propiedad No Encontrada";
                }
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
    public async Task<IActionResult> Guardar(PropiedadDTO ObjPropiedad)
    {
            if (!User.EsAdmin())
            {
                if (User.IdTrabajador() is not int Mio) return this.Prohibido("Su usuario no tiene un trabajador vinculado");
                ObjPropiedad.IdTrabajador = Mio; // un agente siempre registra a su nombre
            }

        var RespuestaAPI = new ResponseAPI<int>();
        try
        {
            if (ServicioImagenes.EsBase64(ObjPropiedad.ImagenUrl))
                throw new InvalidOperationException("Las imágenes ya no se guardan en base64: súbala con api/Imagen/Subir y envíe la ruta");
            var DatosPropiedad = new Propiedad
            {
                Titulo = ObjPropiedad.Titulo,
                Tipo = ObjPropiedad.Tipo,
                Direccion = ObjPropiedad.Direccion,
                Zona = ObjPropiedad.Zona,
                Precio = ObjPropiedad.Precio,
                AreaM2 = ObjPropiedad.AreaM2,
                Habitaciones = ObjPropiedad.Habitaciones,
                Banios = ObjPropiedad.Banios,
                Garajes = ObjPropiedad.Garajes,
                Estado = ObjPropiedad.Estado,
                TipoOperacion = ObjPropiedad.TipoOperacion,
                Descripcion = ObjPropiedad.Descripcion,
                ImagenUrl = ObjPropiedad.ImagenUrl,
                IdTrabajador = ObjPropiedad.IdTrabajador,
                FechaPublicacion = ObjPropiedad.FechaPublicacion,
                Latitud = ObjPropiedad.Latitud,
                Longitud = ObjPropiedad.Longitud
            };
            Contexto.Propiedades.Add(DatosPropiedad);
            await Contexto.SaveChangesAsync();
            if (DatosPropiedad.Id != 0)
            {
                RespuestaAPI.EsCorrecto = true;
                RespuestaAPI.Valor = DatosPropiedad.Id;
                RespuestaAPI.Mensaje = "Propiedad guardada correctamente";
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

    [HttpPut]
    [Route("Modificar/{Cod}")]
    public async Task<IActionResult> Modificar(PropiedadDTO NuevosDatos, int Cod)
    {
            if (!User.EsAdmin())
            {
                var Duenio = await Contexto.Propiedades.Where(x => x.Id == Cod).Select(x => (int?)x.IdTrabajador).FirstOrDefaultAsync();
                if (Duenio == null || !User.PuedeGestionar(Duenio.Value)) return this.Prohibido("Solo puede modificar las propiedades que tiene asignadas");
                NuevosDatos.IdTrabajador = Duenio.Value; // un agente no puede reasignarla
            }

        var RespuestaApi = new ResponseAPI<int>();
        try
        {
            if (ServicioImagenes.EsBase64(NuevosDatos.ImagenUrl))
                throw new InvalidOperationException("Las imágenes ya no se guardan en base64: súbala con api/Imagen/Subir y envíe la ruta");
            var PropiedadBd = await Contexto.Propiedades.FirstOrDefaultAsync(p => p.Id == Cod);
            if (PropiedadBd != null)
            {
                var ImagenAnterior = PropiedadBd.ImagenUrl;
                PropiedadBd.Titulo = NuevosDatos.Titulo;
                PropiedadBd.Tipo = NuevosDatos.Tipo;
                PropiedadBd.Direccion = NuevosDatos.Direccion;
                PropiedadBd.Zona = NuevosDatos.Zona;
                PropiedadBd.Precio = NuevosDatos.Precio;
                PropiedadBd.AreaM2 = NuevosDatos.AreaM2;
                PropiedadBd.Habitaciones = NuevosDatos.Habitaciones;
                PropiedadBd.Banios = NuevosDatos.Banios;
                PropiedadBd.Garajes = NuevosDatos.Garajes;
                PropiedadBd.Estado = NuevosDatos.Estado;
                PropiedadBd.TipoOperacion = NuevosDatos.TipoOperacion;
                PropiedadBd.Descripcion = NuevosDatos.Descripcion;
                PropiedadBd.ImagenUrl = NuevosDatos.ImagenUrl;
                PropiedadBd.IdTrabajador = NuevosDatos.IdTrabajador;
                PropiedadBd.Latitud = NuevosDatos.Latitud;
                PropiedadBd.Longitud = NuevosDatos.Longitud;

                Contexto.Propiedades.Update(PropiedadBd);
                await Contexto.SaveChangesAsync();
                Imagenes.ReemplazarSiCambio(ImagenAnterior, PropiedadBd.ImagenUrl);

                RespuestaApi.EsCorrecto = true;
                RespuestaApi.Valor = PropiedadBd.Id;
            }
            else
            {
                RespuestaApi.EsCorrecto = false;
                RespuestaApi.Mensaje = "Propiedad no encontrada";
            }
        }
        catch (Exception ex)
        {
            RespuestaApi.EsCorrecto = false;
            RespuestaApi.Mensaje = $"{ex.Message} | {ex.InnerException?.Message}";
        }
        return Ok(RespuestaApi);
    }

    [HttpDelete]
    [Route("Eliminar/{Cod}")]
    public async Task<IActionResult> Eliminar(int Cod)
    {
            if (!User.EsAdmin()) return this.Prohibido("Solo un administrador puede eliminar propiedades");

        var RespuestaApi = new ResponseAPI<int>();
        try
        {
            var propiedad = await Contexto.Propiedades
                .Include(p => p.Venta)
                .Include(p => p.Visita)
                .FirstOrDefaultAsync(p => p.Id == Cod);

            if (propiedad != null)
            {
                if (propiedad.Venta.Any() || propiedad.Visita.Any())
                {
                    RespuestaApi.EsCorrecto = false;
                    RespuestaApi.Mensaje = "No se puede eliminar la propiedad porque tiene ventas o visitas asociadas.";
                }
                else
                {
                    Contexto.Propiedades.Remove(propiedad);
                    await Contexto.SaveChangesAsync();
                    Imagenes.Eliminar(propiedad.ImagenUrl);
                    RespuestaApi.EsCorrecto = true;
                    RespuestaApi.Valor = Cod;
                    RespuestaApi.Mensaje = "Propiedad eliminada correctamente";
                }
            }
            else
            {
                RespuestaApi.EsCorrecto = false;
                RespuestaApi.Mensaje = "Propiedad no encontrada";
            }
        }
        catch (Exception ex)
        {
            RespuestaApi.EsCorrecto = false;
            RespuestaApi.Mensaje = ex.Message;
        }
        return Ok(RespuestaApi);
    }
}