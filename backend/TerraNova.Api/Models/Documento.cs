namespace TerraNova.Api.Models;

// Papel de una propiedad (folio real, titulo, plano...). El archivo original es PRIVADO:
// vive fuera de wwwroot y solo se muestra a traves de la API con marca de agua.
public class Documento
{
    public const string Pendiente = "Pendiente";
    public const string Aprobado = "Aprobado";
    public const string Rechazado = "Rechazado";
    public const string TipoFolioReal = "FolioReal";
    public static readonly string[] Tipos = [TipoFolioReal, "Titulo", "Plano", "Impuestos", "Autorizacion", "Otro"];

    public int Id { get; set; }
    public int IdPropiedad { get; set; }
    public string Tipo { get; set; } = null!;
    public string Archivo { get; set; } = null!;
    public string NombreOriginal { get; set; } = null!;
    public long TamanoBytes { get; set; }
    public string Estado { get; set; } = Pendiente;
    public string? Observacion { get; set; }
    public DateTime FechaSubida { get; set; }
    public DateTime? FechaRevision { get; set; }

    public virtual Propiedad IdPropiedadNavigation { get; set; } = null!;
}
