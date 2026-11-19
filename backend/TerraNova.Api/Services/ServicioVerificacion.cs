using Microsoft.EntityFrameworkCore;
using TerraNova.Api.Models;
using TerraNova.Shared;

namespace TerraNova.Api.Services
{
    // Procedimiento de verificacion de un anunciante. Los pasos y los checklists se definen AQUI (en el servidor),
    // asi nadie puede saltearlos desde el navegador.
    //
    //  1. IDENTIDAD   automatico  CI anverso y reverso aprobados (cada uno con su checklist)
    //  2. CONTACTO    manual      llamada / WhatsApp al telefono registrado
    //  3. NIT         manual      padron del SIN (solo si el anunciante informo NIT)
    //  4. TITULARIDAD automatico  al menos una propiedad con folio real aprobado
    public class ServicioVerificacion
    {
        public const string Identidad = "IDENTIDAD", Contacto = "CONTACTO", Nit = "NIT", Titularidad = "TITULARIDAD";
        public const string Pendiente = "Pendiente", Cumplido = "Cumplido", Observado = "Observado", NoAplica = "NoAplica";
        public static readonly string[] PasosManuales = [Contacto, Nit];

        private static readonly (string Codigo, string Titulo, string Descripcion, bool Automatico)[] Pasos =
        [
            (Identidad, "Identidad", "Fotos del CI (anverso y reverso) aprobadas: legibles, vigentes y con el mismo nombre y número de la cuenta.", true),
            (Contacto, "Contacto", "Llamada o WhatsApp al teléfono registrado: la persona atiende y confirma sus datos y que publica sus propiedades.", false),
            (Nit, "NIT", "Consulta en el padrón del SIN: el NIT está activo y a nombre del anunciante.", false),
            (Titularidad, "Titularidad", "Al menos una propiedad con el folio real aprobado (titular coincide o hay autorización del dueño).", true)
        ];

        // Que revisa el equipo en cada tipo de documento antes de aprobarlo
        public static readonly Dictionary<string, ChecklistItemDTO[]> Checklists = new()
        {
            [Documento.TipoCiAnverso] =
            [
                new() { Codigo = "legible", Texto = "Foto completa y legible (sin recortes ni reflejos)" },
                new() { Codigo = "coincide", Texto = "Nombre y número de CI coinciden con los de la cuenta" },
                new() { Codigo = "vigente", Texto = "El CI está vigente (fecha de expiración)" },
                new() { Codigo = "sin_alteraciones", Texto = "Sin señales de edición o alteración" }
            ],
            [Documento.TipoCiReverso] =
            [
                new() { Codigo = "legible", Texto = "Foto completa y legible" },
                new() { Codigo = "corresponde", Texto = "Corresponde al mismo CI del anverso" }
            ],
            [Documento.TipoFolioReal] =
            [
                new() { Codigo = "legible", Texto = "Documento completo y legible" },
                new() { Codigo = "titular", Texto = "El titular es el anunciante, o hay una autorización aprobada del titular" },
                new() { Codigo = "inmueble", Texto = "Ubicación y superficie coinciden con el aviso" },
                new() { Codigo = "gravamenes", Texto = "Sin gravámenes ni anotaciones preventivas que impidan la operación (o el aviso lo informa)" },
                new() { Codigo = "reciente", Texto = "Emitido hace menos de 6 meses" }
            ],
            ["Titulo"] =
            [
                new() { Codigo = "legible", Texto = "Documento completo y legible" },
                new() { Codigo = "titular", Texto = "El titular coincide con el folio real" },
                new() { Codigo = "notarial", Texto = "Datos notariales visibles (notaría, número, fecha)" }
            ],
            ["Plano"] =
            [
                new() { Codigo = "legible", Texto = "Plano legible" },
                new() { Codigo = "inmueble", Texto = "Corresponde a la dirección del aviso" },
                new() { Codigo = "aprobado", Texto = "Tiene sello de aprobación municipal" }
            ],
            ["Impuestos"] =
            [
                new() { Codigo = "legible", Texto = "Comprobante legible" },
                new() { Codigo = "inmueble", Texto = "Corresponde al inmueble del aviso" },
                new() { Codigo = "al_dia", Texto = "Impuestos municipales al día (última gestión vencida pagada)" }
            ],
            ["Autorizacion"] =
            [
                new() { Codigo = "legible", Texto = "Documento legible" },
                new() { Codigo = "firmada", Texto = "Firmada por el titular que figura en el folio real" },
                new() { Codigo = "identifica", Texto = "Identifica al anunciante y al inmueble" },
                new() { Codigo = "vigente", Texto = "Vigente (sin fecha de vencimiento pasada)" }
            ],
            ["Otro"] =
            [
                new() { Codigo = "legible", Texto = "Documento legible" },
                new() { Codigo = "pertinente", Texto = "Es pertinente para la propiedad o la cuenta" }
            ]
        };

        private readonly TerraNovaDbContext Contexto;

        public ServicioVerificacion(TerraNovaDbContext contexto) => Contexto = contexto;

        public async Task<List<PasoVerificacionDTO>> CalcularPasos(Trabajador T)
        {
            var Manuales = await Contexto.VerificacionPasos.AsNoTracking().Where(p => p.IdTrabajador == T.Id).ToListAsync();
            var DocsCi = await Contexto.Documentos.AsNoTracking()
                .Where(d => d.IdTrabajador == T.Id && d.IdPropiedad == null)
                .Select(d => new { d.Tipo, d.Estado, d.Observacion, d.RevisadoPor, d.FechaRevision })
                .ToListAsync();
            var Folios = await Contexto.Documentos.AsNoTracking()
                .Where(d => d.IdTrabajador == T.Id && d.IdPropiedad != null && d.Tipo == Documento.TipoFolioReal)
                .Select(d => new { d.Estado, d.Observacion, d.RevisadoPor, d.FechaRevision })
                .ToListAsync();

            var Resultado = new List<PasoVerificacionDTO>();
            foreach (var (Codigo, Titulo, Descripcion, Automatico) in Pasos)
            {
                var Paso = new PasoVerificacionDTO
                {
                    Codigo = Codigo, Titulo = Titulo, Descripcion = Descripcion, Automatico = Automatico,
                    Obligatorio = Codigo != Nit || !string.IsNullOrWhiteSpace(T.Nit),
                    Estado = Pendiente
                };

                switch (Codigo)
                {
                    case Identidad:
                    {
                        var Aprobados = Documento.TiposCuenta.All(Tipo => DocsCi.Any(d => d.Tipo == Tipo && d.Estado == Documento.Aprobado));
                        var Rechazado = DocsCi.FirstOrDefault(d => d.Estado == Documento.Rechazado
                            && !DocsCi.Any(o => o.Tipo == d.Tipo && o.Estado != Documento.Rechazado));
                        if (Aprobados)
                        {
                            Paso.Estado = Cumplido;
                            var Ultimo = DocsCi.Where(d => d.Estado == Documento.Aprobado).OrderByDescending(d => d.FechaRevision).First();
                            (Paso.RevisadoPor, Paso.Fecha) = (Ultimo.RevisadoPor, Ultimo.FechaRevision);
                        }
                        else if (Rechazado is not null)
                        {
                            Paso.Estado = Observado;
                            (Paso.Nota, Paso.RevisadoPor, Paso.Fecha) = ($"CI rechazado: {Rechazado.Observacion}", Rechazado.RevisadoPor, Rechazado.FechaRevision);
                        }
                        break;
                    }
                    case Titularidad:
                    {
                        var Aprobado = Folios.Where(f => f.Estado == Documento.Aprobado).OrderByDescending(f => f.FechaRevision).FirstOrDefault();
                        if (Aprobado is not null)
                        {
                            Paso.Estado = Cumplido;
                            (Paso.RevisadoPor, Paso.Fecha) = (Aprobado.RevisadoPor, Aprobado.FechaRevision);
                        }
                        else if (Folios.Count > 0 && Folios.All(f => f.Estado == Documento.Rechazado))
                        {
                            var R = Folios.OrderByDescending(f => f.FechaRevision).First();
                            Paso.Estado = Observado;
                            (Paso.Nota, Paso.RevisadoPor, Paso.Fecha) = ($"Folio real rechazado: {R.Observacion}", R.RevisadoPor, R.FechaRevision);
                        }
                        break;
                    }
                    default:
                    {
                        if (!Paso.Obligatorio)
                        {
                            Paso.Estado = NoAplica;
                            Paso.Descripcion += " (No informó NIT.)";
                            break;
                        }
                        var Guardado = Manuales.FirstOrDefault(m => m.Codigo == Codigo);
                        if (Guardado is not null)
                            (Paso.Estado, Paso.Nota, Paso.RevisadoPor, Paso.Fecha) = (Guardado.Estado, Guardado.Nota, Guardado.RevisadoPor, Guardado.Fecha);
                        break;
                    }
                }
                Resultado.Add(Paso);
            }
            return Resultado;
        }

        public static List<string> Faltantes(IEnumerable<PasoVerificacionDTO> Pasos) =>
            Pasos.Where(p => p.Obligatorio && p.Estado != Cumplido).Select(p => p.Titulo).ToList();

        public void Registrar(int IdTrabajador, string Usuario, string Accion, string? Detalle = null) =>
            Contexto.VerificacionEventos.Add(new VerificacionEvento
            {
                IdTrabajador = IdTrabajador,
                Usuario = Usuario,
                Accion = Accion,
                Detalle = Detalle is { Length: > 500 } ? Detalle[..500] : Detalle,
                Fecha = DateTime.Now
            });
    }
}
