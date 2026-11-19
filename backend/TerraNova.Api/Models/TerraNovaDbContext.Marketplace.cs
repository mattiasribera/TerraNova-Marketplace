using Microsoft.EntityFrameworkCore;

namespace TerraNova.Api.Models;

// Tablas propias del marketplace (separadas del contexto original para no mezclar)
public partial class TerraNovaDbContext
{
    public virtual DbSet<Plan> Planes { get; set; }

    public virtual DbSet<Consulta> Consultas { get; set; }

    partial void OnModelCreatingPartial(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Propiedad>(entity =>
            entity.Property(e => e.Destacada).HasDefaultValue(false));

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
