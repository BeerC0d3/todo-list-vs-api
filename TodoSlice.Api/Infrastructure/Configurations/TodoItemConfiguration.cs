using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TodoSlice.Api.Domain;

namespace TodoSlice.Api.Infrastructure.Configurations;

public sealed class TodoItemConfiguration : IEntityTypeConfiguration<TodoItem>
{
    public void Configure(EntityTypeBuilder<TodoItem> builder)
    {
        builder.ToTable("todo_items");

        builder.HasKey(t => t.Id);

        builder.Property(t => t.Titulo)
            .IsRequired()
            .HasMaxLength(150);

        builder.Property(t => t.Descripcion)
            .HasMaxLength(500);

        builder.Property(t => t.EstaCompletada)
            .IsRequired()
            .HasDefaultValue(false);

        builder.Property(t => t.FechaCreacionUtc)
            .IsRequired();

        builder.Property(t => t.FechaActualizacionUtc);

        builder.HasIndex(t => t.UsuarioId);

        builder.HasOne(t => t.Usuario)
            .WithMany(u => u.TodoItems)
            .HasForeignKey(t => t.UsuarioId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
