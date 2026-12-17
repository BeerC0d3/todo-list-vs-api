using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TodoSlice.Api.Domain;

namespace TodoSlice.Api.Infrastructure.Configurations;

public sealed class PermisoConfiguration : IEntityTypeConfiguration<Permiso>
{
    public void Configure(EntityTypeBuilder<Permiso> builder)
    {
        builder.ToTable("permisos");

        builder.HasKey(p => p.Id);

        builder.Property(p => p.Codigo)
            .IsRequired()
            .HasMaxLength(100);

        builder.HasIndex(p => p.Codigo)
            .IsUnique();

        builder.Property(p => p.Descripcion)
            .HasMaxLength(200);

        builder.Property(p => p.Modulo)
            .IsRequired()
            .HasMaxLength(50);
    }
}
