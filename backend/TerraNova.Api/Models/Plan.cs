namespace TerraNova.Api.Models;

// Plan de publicacion: la plataforma cobra por publicar/destacar, nunca por la operacion
public class Plan
{
    public int Id { get; set; }
    public string Nombre { get; set; } = null!;
    public string Descripcion { get; set; } = null!;
    public decimal PrecioMensualBs { get; set; }
    public int MaxPublicaciones { get; set; }
    public int MaxDestacadas { get; set; }
    public bool Activo { get; set; }
}
