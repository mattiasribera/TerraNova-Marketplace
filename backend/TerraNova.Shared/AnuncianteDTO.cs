using System.ComponentModel.DataAnnotations;

namespace TerraNova.Shared
{
    // ===== Fase 2: anunciantes, planes pagos y verificacion =====

    public class RegistroAnuncianteDTO
    {
        [Required(ErrorMessage = "El nombre es obligatorio"), StringLength(100, MinimumLength = 2)]
        public string Nombre { get; set; } = string.Empty;

        [Required(ErrorMessage = "El apellido es obligatorio"), StringLength(100, MinimumLength = 2)]
        public string Apellido { get; set; } = string.Empty;

        [Required(ErrorMessage = "El CI es obligatorio"), RegularExpression(@"^[0-9]{5,10}(-?[0-9A-Z]{1,3})?$", ErrorMessage = "CI inválido")]
        public string Ci { get; set; } = string.Empty;

        [RegularExpression(@"^[0-9]{6,15}$", ErrorMessage = "NIT inválido (solo números)")]
        public string? Nit { get; set; }

        [Required(ErrorMessage = "El teléfono es obligatorio"), RegularExpression(@"^\+?[0-9 ]{7,20}$", ErrorMessage = "Teléfono inválido")]
        public string Telefono { get; set; } = string.Empty;

        [Required(ErrorMessage = "El email es obligatorio"), EmailAddress(ErrorMessage = "Email inválido"), StringLength(150)]
        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = "El usuario es obligatorio"), RegularExpression(@"^[a-zA-Z0-9._-]{4,30}$", ErrorMessage = "Usuario: 4 a 30 letras, números, punto o guion")]
        public string NombreUsuario { get; set; } = string.Empty;

        [Required(ErrorMessage = "La contraseña es obligatoria"), StringLength(100, MinimumLength = 8, ErrorMessage = "La contraseña debe tener al menos 8 caracteres")]
        public string Contrasena { get; set; } = string.Empty;

        // Declara ser el dueño o estar autorizado, y acepta terminos y privacidad
        public bool AceptaTerminos { get; set; }
    }

    public class PerfilAnuncianteDTO
    {
        public string Nombre { get; set; } = string.Empty;
        public string Apellido { get; set; } = string.Empty;
        public string Ci { get; set; } = string.Empty;
        public string? Nit { get; set; }
        public string Telefono { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public bool Verificado { get; set; }
        public string? ObservacionVerificacion { get; set; }
        public PlanDTO Plan { get; set; } = new();
        public DateTime? PlanVence { get; set; }
        public int PublicacionesUsadas { get; set; }
        public int DestacadasUsadas { get; set; }
        public bool TieneSolicitudPendiente { get; set; }
    }

    public class ModificarPerfilDTO
    {
        [Required(ErrorMessage = "El teléfono es obligatorio"), RegularExpression(@"^\+?[0-9 ]{7,20}$", ErrorMessage = "Teléfono inválido")]
        public string Telefono { get; set; } = string.Empty;

        [RegularExpression(@"^[0-9]{6,15}$", ErrorMessage = "NIT inválido (solo números)")]
        public string? Nit { get; set; }
    }

    // Propiedad tal como la ve y edita su anunciante
    public class AnuncioDTO
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "El título es obligatorio"), StringLength(150, MinimumLength = 5)]
        public string Titulo { get; set; } = string.Empty;

        [Required, RegularExpression("^(Casa|Departamento|Terreno|Oficina|Local)$", ErrorMessage = "Tipo inválido")]
        public string Tipo { get; set; } = "Casa";

        [Required, RegularExpression("^(Venta|Alquiler)$", ErrorMessage = "Operación inválida")]
        public string TipoOperacion { get; set; } = "Venta";

        [Required(ErrorMessage = "La dirección es obligatoria"), StringLength(250)]
        public string Direccion { get; set; } = string.Empty;

        [Required(ErrorMessage = "La zona es obligatoria"), StringLength(100)]
        public string Zona { get; set; } = string.Empty;

        [Range(1, 100_000_000, ErrorMessage = "El precio debe ser mayor a 0")]
        public decimal Precio { get; set; }

        [Range(1, 1_000_000, ErrorMessage = "La superficie debe ser mayor a 0")]
        public double AreaM2 { get; set; }

        [Range(0, 50)] public int Habitaciones { get; set; }
        [Range(0, 50)] public int Banios { get; set; }
        [Range(0, 50)] public int Garajes { get; set; }

        [Required, RegularExpression("^(Disponible|Reservada|Vendida|Retirada)$", ErrorMessage = "Estado inválido")]
        public string Estado { get; set; } = "Disponible";

        [StringLength(4000)]
        public string? Descripcion { get; set; }

        [StringLength(300)]
        public string? ImagenUrl { get; set; }

        [Range(-90, 90)] public double? Latitud { get; set; }
        [Range(-180, 180)] public double? Longitud { get; set; }

        public bool Destacada { get; set; }

        [StringLength(50)]
        public string? FolioReal { get; set; }

        public DateTime FechaPublicacion { get; set; }
        public int ConsultasNuevas { get; set; }
        public bool DocumentacionVerificada { get; set; }
        public int DocumentosPendientes { get; set; }
    }

    public class SolicitudPlanDTO
    {
        [Range(1, int.MaxValue, ErrorMessage = "Plan inválido")]
        public int IdPlan { get; set; }

        [Required, RegularExpression("^(QR|Transferencia)$", ErrorMessage = "Método de pago inválido")]
        public string MetodoPago { get; set; } = "QR";

        [Required(ErrorMessage = "Indique el número de comprobante"), StringLength(100, MinimumLength = 4)]
        public string ReferenciaPago { get; set; } = string.Empty;
    }

    public class SuscripcionDTO
    {
        public int Id { get; set; }
        public string Plan { get; set; } = string.Empty;
        public string Anunciante { get; set; } = string.Empty;
        public string? NitAnunciante { get; set; }
        public string Estado { get; set; } = string.Empty;
        public decimal MontoBs { get; set; }
        public string MetodoPago { get; set; } = string.Empty;
        public string ReferenciaPago { get; set; } = string.Empty;
        public string? NumeroFactura { get; set; }
        public string? Observacion { get; set; }
        public DateTime FechaSolicitud { get; set; }
        public DateTime? FechaInicio { get; set; }
        public DateTime? FechaFin { get; set; }
    }

    public class AprobarPagoDTO
    {
        [Required(ErrorMessage = "Indique el número de factura"), StringLength(50, MinimumLength = 1)]
        public string NumeroFactura { get; set; } = string.Empty;
    }

    public class MotivoDTO
    {
        [Required(ErrorMessage = "Indique el motivo"), StringLength(300, MinimumLength = 3)]
        public string Motivo { get; set; } = string.Empty;
    }

    public class AnunciantePendienteDTO
    {
        public int IdTrabajador { get; set; }
        public string NombreCompleto { get; set; } = string.Empty;
        public string Ci { get; set; } = string.Empty;
        public string? Nit { get; set; }
        public string Telefono { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public DateOnly FechaRegistro { get; set; }
        public int Propiedades { get; set; }
        public string? ObservacionVerificacion { get; set; }
        public int PasosCumplidos { get; set; }
        public int PasosObligatorios { get; set; }
    }

    // ===== Fase 3: documentos y administracion =====

    public class DocumentoDTO
    {
        public int Id { get; set; }
        // null = documento de la cuenta (CI)
        public int? IdPropiedad { get; set; }
        public string TituloPropiedad { get; set; } = string.Empty;
        public int IdTrabajador { get; set; }
        public string Anunciante { get; set; } = string.Empty;
        public string Tipo { get; set; } = string.Empty;
        public string NombreOriginal { get; set; } = string.Empty;
        public long TamanoBytes { get; set; }
        public string Estado { get; set; } = string.Empty;
        public string? Observacion { get; set; }
        public DateTime FechaSubida { get; set; }
        public DateTime? FechaRevision { get; set; }
        public List<string> ChecksCumplidos { get; set; } = new();
        public string? RevisadoPor { get; set; }
    }

    public class AdminResumenDTO
    {
        public int Anunciantes { get; set; }
        public int AnunciantesPendientes { get; set; }
        public int AnunciantesSuspendidos { get; set; }
        public int PropiedadesPublicadas { get; set; }
        public int PropiedadesOcultas { get; set; }
        public int DocumentosPendientes { get; set; }
        public int PagosPendientes { get; set; }
        public decimal IngresosMesBs { get; set; }
        public int SuscripcionesActivas { get; set; }
        public int ConsultasMes { get; set; }
    }

    public class AnuncianteResumenDTO
    {
        public int IdTrabajador { get; set; }
        public string NombreCompleto { get; set; } = string.Empty;
        public string Ci { get; set; } = string.Empty;
        public string? Nit { get; set; }
        public string Telefono { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public bool Verificado { get; set; }
        public bool Activo { get; set; }
        public string Plan { get; set; } = string.Empty;
        public DateTime? PlanVence { get; set; }
        public int PropiedadesActivas { get; set; }
        public int DocumentosPendientes { get; set; }
        public DateOnly FechaRegistro { get; set; }
    }

    public class AnuncianteDetalleDTO : AnuncianteResumenDTO
    {
        public string? ObservacionVerificacion { get; set; }
        public string? MotivoSuspension { get; set; }
        public List<AnuncioDTO> Propiedades { get; set; } = new();
        public List<DocumentoDTO> Documentos { get; set; } = new();
        public List<SuscripcionDTO> Suscripciones { get; set; } = new();
    }

    // ===== Fase 4: procedimiento de verificacion =====

    public class PasoVerificacionDTO
    {
        public string Codigo { get; set; } = string.Empty;
        public string Titulo { get; set; } = string.Empty;
        public string Descripcion { get; set; } = string.Empty;
        public bool Automatico { get; set; }
        public bool Obligatorio { get; set; }
        public string Estado { get; set; } = "Pendiente";
        public string? Nota { get; set; }
        public string? RevisadoPor { get; set; }
        public DateTime? Fecha { get; set; }
    }

    public class EventoVerificacionDTO
    {
        public DateTime Fecha { get; set; }
        public string Usuario { get; set; } = string.Empty;
        public string Accion { get; set; } = string.Empty;
        public string? Detalle { get; set; }
    }

    public class ChecklistItemDTO
    {
        public string Codigo { get; set; } = string.Empty;
        public string Texto { get; set; } = string.Empty;
    }

    public class ProcedimientoVerificacionDTO
    {
        public int IdTrabajador { get; set; }
        public string NombreCompleto { get; set; } = string.Empty;
        public string Ci { get; set; } = string.Empty;
        public string? Nit { get; set; }
        public string Telefono { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public bool Verificado { get; set; }
        public bool Activo { get; set; }
        public string? ObservacionVerificacion { get; set; }
        public List<PasoVerificacionDTO> Pasos { get; set; } = new();
        public bool PuedeAprobar { get; set; }
        public List<string> Faltantes { get; set; } = new();
        public List<DocumentoDTO> DocumentosCuenta { get; set; } = new();
        public List<EventoVerificacionDTO> Eventos { get; set; } = new();
    }

    public class MiVerificacionDTO
    {
        public bool Verificado { get; set; }
        public string? ObservacionVerificacion { get; set; }
        public List<PasoVerificacionDTO> Pasos { get; set; } = new();
        public List<DocumentoDTO> DocumentosCuenta { get; set; } = new();
    }

    public class CambioPasoDTO
    {
        [Required, RegularExpression("^(Cumplido|Observado|Pendiente)$", ErrorMessage = "Estado inválido")]
        public string Estado { get; set; } = string.Empty;

        [StringLength(500)]
        public string? Nota { get; set; }
    }

    public class AprobarDocumentoDTO
    {
        public List<string> Checks { get; set; } = new();
    }
}
