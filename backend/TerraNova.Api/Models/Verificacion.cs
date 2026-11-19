namespace TerraNova.Api.Models;

// Estado de un paso MANUAL del procedimiento de verificacion de un anunciante
public class VerificacionPaso
{
    public int IdTrabajador { get; set; }
    public string Codigo { get; set; } = null!;
    public string Estado { get; set; } = null!;
    public string? Nota { get; set; }
    public string RevisadoPor { get; set; } = null!;
    public DateTime Fecha { get; set; }
}

// Historial de auditoria de la verificacion y la moderacion
public class VerificacionEvento
{
    public int Id { get; set; }
    public int IdTrabajador { get; set; }
    public string Accion { get; set; } = null!;
    public string? Detalle { get; set; }
    public string Usuario { get; set; } = null!;
    public DateTime Fecha { get; set; }
}
