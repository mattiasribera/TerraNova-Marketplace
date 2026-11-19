namespace TerraNova.Api.Models;

// Pago de un plan informado por el anunciante. El admin lo aprueba con el numero de factura.
public class Suscripcion
{
    public const string Pendiente = "Pendiente";
    public const string Activa = "Activa";
    public const string Rechazada = "Rechazada";
    public const string Reemplazada = "Reemplazada";

    public int Id { get; set; }
    public int IdTrabajador { get; set; }
    public int IdPlan { get; set; }
    public string Estado { get; set; } = Pendiente;
    public decimal MontoBs { get; set; }
    public string MetodoPago { get; set; } = null!;
    public string ReferenciaPago { get; set; } = null!;
    public string? NumeroFactura { get; set; }
    public string? Observacion { get; set; }
    public DateTime FechaSolicitud { get; set; }
    public DateTime? FechaInicio { get; set; }
    public DateTime? FechaFin { get; set; }

    public virtual Trabajador IdTrabajadorNavigation { get; set; } = null!;
    public virtual Plan IdPlanNavigation { get; set; } = null!;
}
