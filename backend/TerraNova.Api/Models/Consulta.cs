namespace TerraNova.Api.Models;

// Mensaje que deja un visitante del sitio publico sobre una propiedad (contacto o pedido de visita)
public class Consulta
{
    public int Id { get; set; }
    public int IdPropiedad { get; set; }
    public string Tipo { get; set; } = null!;
    public string Nombre { get; set; } = null!;
    public string Telefono { get; set; } = null!;
    public string? Email { get; set; }
    public string? Mensaje { get; set; }
    public DateTime? FechaPreferida { get; set; }
    public bool AceptaPrivacidad { get; set; }
    public string Estado { get; set; } = "Nueva";
    public DateTime FechaCreacion { get; set; }

    public virtual Propiedad IdPropiedadNavigation { get; set; } = null!;
}
