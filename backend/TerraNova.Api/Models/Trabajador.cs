using System;
using System.Collections.Generic;

namespace TerraNova.Api.Models;

public partial class Trabajador
{
    public int Id { get; set; }

    public string Nombre { get; set; } = null!;

    public string Apellido { get; set; } = null!;

    public string Ci { get; set; } = null!;

    public string Cargo { get; set; } = null!;

    public string Telefono { get; set; } = null!;

    public string Email { get; set; } = null!;

    public decimal PorcentajeComision { get; set; }

    public DateOnly FechaContratacion { get; set; }

    public string? FotoUrl { get; set; }

    public DateOnly? FechaNacimiento { get; set; }

    public bool Activo { get; set; }

    // Marketplace: datos de los anunciantes (Cargo = "Anunciante")
    public string? Nit { get; set; }
    public bool Verificado { get; set; }
    public DateTime? FechaVerificacion { get; set; }
    public string? ObservacionVerificacion { get; set; }
    public string? MotivoSuspension { get; set; }

    public virtual ICollection<Suscripcion> Suscripciones { get; set; } = new List<Suscripcion>();

    public virtual ICollection<Documento> Documentos { get; set; } = new List<Documento>();

    public virtual ICollection<Propiedad> Propiedades { get; set; } = new List<Propiedad>();

    public virtual ICollection<Usuario> Usuarios { get; set; } = new List<Usuario>();

    public virtual ICollection<Venta> Venta { get; set; } = new List<Venta>();

    public virtual ICollection<Visita> Visita { get; set; } = new List<Visita>();
}
