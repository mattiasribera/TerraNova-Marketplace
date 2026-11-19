using System.ComponentModel.DataAnnotations;

namespace TerraNova.Shared
{
    // ===== DTOs del sitio publico (marketplace) =====
    // Solo llevan lo que cualquier visitante puede ver: nunca CI, comision ni email del agente.

    public class PropiedadPublicaDTO
    {
        public int Id { get; set; }
        public string Titulo { get; set; } = string.Empty;
        public string Tipo { get; set; } = string.Empty;
        public string TipoOperacion { get; set; } = string.Empty;
        public string Direccion { get; set; } = string.Empty;
        public string Zona { get; set; } = string.Empty;
        public decimal Precio { get; set; }
        public double AreaM2 { get; set; }
        public int Habitaciones { get; set; }
        public int Banios { get; set; }
        public int Garajes { get; set; }
        public string Estado { get; set; } = string.Empty;
        public string? Descripcion { get; set; }
        public string? ImagenUrl { get; set; }
        public double? Latitud { get; set; }
        public double? Longitud { get; set; }
        public bool Destacada { get; set; }
        // Un administrador reviso el folio real (los documentos NO son publicos, solo esta marca)
        public bool DocumentacionVerificada { get; set; }
        public DateTime FechaPublicacion { get; set; }
        // Nombre visible de quien publica (agente o dueño); el contacto va por el formulario
        public string Anunciante { get; set; } = string.Empty;
    }

    public class PaginaDTO<T>
    {
        public List<T> Elementos { get; set; } = new();
        public int Total { get; set; }
        public int Pagina { get; set; }
        public int TamanioPagina { get; set; }
    }

    public class ConsultaNuevaDTO
    {
        [Range(1, int.MaxValue, ErrorMessage = "Propiedad inválida")]
        public int IdPropiedad { get; set; }

        [Required, RegularExpression("^(Contacto|Visita)$", ErrorMessage = "Tipo inválido")]
        public string Tipo { get; set; } = "Contacto";

        [Required(ErrorMessage = "El nombre es obligatorio"), StringLength(150, MinimumLength = 2)]
        public string Nombre { get; set; } = string.Empty;

        [Required(ErrorMessage = "El teléfono es obligatorio"), RegularExpression(@"^\+?[0-9 ]{7,20}$", ErrorMessage = "Teléfono inválido")]
        public string Telefono { get; set; } = string.Empty;

        [EmailAddress(ErrorMessage = "Email inválido"), StringLength(150)]
        public string? Email { get; set; }

        [StringLength(1000)]
        public string? Mensaje { get; set; }

        public DateTime? FechaPreferida { get; set; }

        // Consentimiento explicito para usar los datos (politica de privacidad)
        public bool AceptaPrivacidad { get; set; }
    }

    public class ConsultaDTO
    {
        public int Id { get; set; }
        public int IdPropiedad { get; set; }
        public string TituloPropiedad { get; set; } = string.Empty;
        public string Tipo { get; set; } = string.Empty;
        public string Nombre { get; set; } = string.Empty;
        public string Telefono { get; set; } = string.Empty;
        public string? Email { get; set; }
        public string? Mensaje { get; set; }
        public DateTime? FechaPreferida { get; set; }
        public string Estado { get; set; } = string.Empty;
        public DateTime FechaCreacion { get; set; }
    }

    public class PlanDTO
    {
        public int Id { get; set; }
        public string Nombre { get; set; } = string.Empty;
        public string Descripcion { get; set; } = string.Empty;
        public decimal PrecioMensualBs { get; set; }
        public int MaxPublicaciones { get; set; }
        public int MaxDestacadas { get; set; }
    }
}
