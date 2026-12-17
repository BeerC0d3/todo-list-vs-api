using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TodoSlice.Api.Domain;

namespace TodoSlice.Api.Infrastructure.Configurations;

public sealed class RolConfiguration : IEntityTypeConfiguration<Rol>
{
    public void Configure(EntityTypeBuilder<Rol> builder)
    {
        builder.ToTable("roles");

        builder.HasKey(r => r.Id);

        builder.Property(r => r.Nombre)
            .IsRequired()
            .HasMaxLength(50);

        builder.HasIndex(r => r.Nombre)
            .IsUnique();

        builder.Property(r => r.Descripcion)
            .HasMaxLength(200);

        builder.Property(r => r.EsSistema)
            .IsRequired()
            .HasDefaultValue(false);

        builder.Property(r => r.FechaCreacionUtc)
            .IsRequired();
    }
}
