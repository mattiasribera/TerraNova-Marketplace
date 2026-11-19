using Microsoft.EntityFrameworkCore;

namespace TerraNova.Api.Models;

// Tablas propias del marketplace (separadas del contexto original para no mezclar)
public partial class TerraNovaDbContext
{
    public virtual DbSet<Plan> Planes { get; set; }

    public virtual DbSet<Consulta> Consultas { get; set; }

    public virtual DbSet<Suscripcion> Suscripciones { get; set; }

    public virtual DbSet<Documento> Documentos { get; set; }

    public virtual DbSet<VerificacionPaso> VerificacionPasos { get; set; }

    public virtual DbSet<VerificacionEvento> VerificacionEventos { get; set; }

    partial void OnModelCreatingPartial(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Propiedad>(entity =>
        {
            entity.Property(e => e.Destacada).HasDefaultValue(false);
            entity.Property(e => e.FolioReal).HasMaxLength(50);
            entity.Property(e => e.MotivoRetiro).HasMaxLength(300);
        });

        modelBuilder.Entity<Trabajador>(entity =>
        {
            entity.Property(e => e.Nit).HasMaxLength(20);
            entity.Property(e => e.FechaVerificacion).HasColumnType("datetime");
            entity.Property(e => e.ObservacionVerificacion).HasMaxLength(300);
            entity.Property(e => e.MotivoSuspension).HasMaxLength(300);
        });

        modelBuilder.Entity<Documento>(entity =>
        {
            entity.ToTable("Documentos");
            entity.Property(e => e.Tipo).HasMaxLength(20);
            entity.Property(e => e.Archivo).HasMaxLength(100);
            entity.Property(e => e.NombreOriginal).HasMaxLength(200);
            entity.Property(e => e.Estado).HasMaxLength(20);
            entity.Property(e => e.Observacion).HasMaxLength(300);
            entity.Property(e => e.FechaSubida).HasColumnType("datetime");
            entity.Property(e => e.FechaRevision).HasColumnType("datetime");
            entity.Property(e => e.ChecksCumplidos).HasMaxLength(500);
            entity.Property(e => e.RevisadoPor).HasMaxLength(50);
            entity.HasOne(d => d.IdPropiedadNavigation).WithMany(p => p.Documentos)
                .HasForeignKey(d => d.IdPropiedad)
                .OnDelete(DeleteBehavior.Cascade)
                .HasConstraintName("FK_Documentos_Propiedades");
            entity.HasOne(d => d.IdTrabajadorNavigation).WithMany(t => t.Documentos)
                .HasForeignKey(d => d.IdTrabajador)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Documentos_Trabajadores");
        });

        modelBuilder.Entity<VerificacionPaso>(entity =>
        {
            entity.ToTable("VerificacionPasos");
            entity.HasKey(e => new { e.IdTrabajador, e.Codigo });
            entity.Property(e => e.Codigo).HasMaxLength(20);
            entity.Property(e => e.Estado).HasMaxLength(20);
            entity.Property(e => e.Nota).HasMaxLength(500);
            entity.Property(e => e.RevisadoPor).HasMaxLength(50);
            entity.Property(e => e.Fecha).HasColumnType("datetime");
        });

        modelBuilder.Entity<VerificacionEvento>(entity =>
        {
            entity.ToTable("VerificacionEventos");
            entity.Property(e => e.Accion).HasMaxLength(60);
            entity.Property(e => e.Detalle).HasMaxLength(500);
            entity.Property(e => e.Usuario).HasMaxLength(50);
            entity.Property(e => e.Fecha).HasColumnType("datetime");
        });

        modelBuilder.Entity<Suscripcion>(entity =>
        {
            entity.ToTable("Suscripciones");
            entity.Property(e => e.Estado).HasMaxLength(20);
            entity.Property(e => e.MontoBs).HasColumnType("decimal(10, 2)");
            entity.Property(e => e.MetodoPago).HasMaxLength(20);
            entity.Property(e => e.ReferenciaPago).HasMaxLength(100);
            entity.Property(e => e.NumeroFactura).HasMaxLength(50);
            entity.Property(e => e.Observacion).HasMaxLength(300);
            entity.Property(e => e.FechaSolicitud).HasColumnType("datetime");
            entity.Property(e => e.FechaInicio).HasColumnType("datetime");
            entity.Property(e => e.FechaFin).HasColumnType("datetime");
            entity.HasOne(d => d.IdTrabajadorNavigation).WithMany(p => p.Suscripciones)
                .HasForeignKey(d => d.IdTrabajador).HasConstraintName("FK_Suscripciones_Trabajadores");
            entity.HasOne(d => d.IdPlanNavigation).WithMany()
                .HasForeignKey(d => d.IdPlan).HasConstraintName("FK_Suscripciones_Planes");
        });

        modelBuilder.Entity<Plan>(entity =>
        {
            entity.ToTable("Planes");
            entity.Property(e => e.Nombre).HasMaxLength(50);
            entity.Property(e => e.Descripcion).HasMaxLength(300);
            entity.Property(e => e.PrecioMensualBs).HasColumnType("decimal(10, 2)");
        });

        modelBuilder.Entity<Consulta>(entity =>
        {
            entity.ToTable("Consultas");
            entity.Property(e => e.Tipo).HasMaxLength(20);
            entity.Property(e => e.Nombre).HasMaxLength(150);
            entity.Property(e => e.Telefono).HasMaxLength(20);
            entity.Property(e => e.Email).HasMaxLength(150);
            entity.Property(e => e.Mensaje).HasMaxLength(1000);
            entity.Property(e => e.FechaPreferida).HasColumnType("datetime");
            entity.Property(e => e.Estado).HasMaxLength(20).HasDefaultValue("Nueva");
            entity.Property(e => e.FechaCreacion).HasColumnType("datetime").HasDefaultValueSql("(getdate())");

            entity.HasOne(d => d.IdPropiedadNavigation).WithMany(p => p.Consultas)
                .HasForeignKey(d => d.IdPropiedad)
                .OnDelete(DeleteBehavior.Cascade)
                .HasConstraintName("FK_Consultas_Propiedades");
        });
    }
}
