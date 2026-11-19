namespace TerraNova.Api.Models;

// Papel de una propiedad (folio real, titulo, plano...). El archivo original es PRIVADO:
// vive fuera de wwwroot y solo se muestra a traves de la API con marca de agua.
public class Documento
{
    public const string Pendiente = "Pendiente";
    public const string Aprobado = "Aprobado";
    public const string Rechazado = "Rechazado";
    public const string TipoFolioReal = "FolioReal";
    public const string TipoCiAnverso = "CiAnverso";
    public const string TipoCiReverso = "CiReverso";
    // Documentos de una PROPIEDAD
    public static readonly string[] Tipos = [TipoFolioReal, "Titulo", "Plano", "Impuestos", "Autorizacion", "Otro"];
    // Documentos de la CUENTA (identidad del anunciante)
    public static readonly string[] TiposCuenta = [TipoCiAnverso, TipoCiReverso];

    public int Id { get; set; }
    // null = documento de la cuenta (CI); si no, de esa propiedad
    public int? IdPropiedad { get; set; }
    // Dueño del documento (siempre informado): las reglas de acceso usan este campo
    public int? IdTrabajador { get; set; }
    public string Tipo { get; set; } = null!;
    public string Archivo { get; set; } = null!;
    public string NombreOriginal { get; set; } = null!;
    public long TamanoBytes { get; set; }
    public string Estado { get; set; } = Pendiente;
    public string? Observacion { get; set; }
    public DateTime FechaSubida { get; set; }
    public DateTime? FechaRevision { get; set; }
    // Codigos del checklist que el revisor confirmo, separados por coma
    public string? ChecksCumplidos { get; set; }
    public string? RevisadoPor { get; set; }

    public virtual Propiedad? IdPropiedadNavigation { get; set; }
    public virtual Trabajador? IdTrabajadorNavigation { get; set; }
}
