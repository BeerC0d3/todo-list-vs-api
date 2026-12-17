using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TodoSlice.Api.Domain;

namespace TodoSlice.Api.Infrastructure.Configurations;

public sealed class RefreshTokenConfiguration : IEntityTypeConfiguration<RefreshToken>
{
    public void Configure(EntityTypeBuilder<RefreshToken> builder)
    {
        builder.ToTable("refresh_tokens");

        builder.HasKey(rt => rt.Id);

        builder.Property(rt => rt.TokenHash)
            .IsRequired()
            .HasMaxLength(64);

        builder.HasIndex(rt => rt.TokenHash)
            .IsUnique();

        builder.HasIndex(rt => rt.UsuarioId);

        builder.Property(rt => rt.ExpiraEnUtc)
            .IsRequired();

        builder.Property(rt => rt.CreadoEnUtc)
            .IsRequired();

        builder.Property(rt => rt.RevocadoEnUtc);

        builder.Property(rt => rt.ReemplazadoPorTokenHash)
            .HasMaxLength(64);

        builder.Ignore(rt => rt.EstaActivo);
        builder.Ignore(rt => rt.EstaExpirado);
        builder.Ignore(rt => rt.EstaRevocado);

        builder.HasOne(rt => rt.Usuario)
            .WithMany(u => u.RefreshTokens)
            .HasForeignKey(rt => rt.UsuarioId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
