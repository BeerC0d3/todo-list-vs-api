namespace TodoSlice.Api.Domain;

public sealed class TodoItem
{
    public Guid Id { get; private set; }
    public string Titulo { get; private set; } = string.Empty;
    public string? Descripcion { get; private set; }
    public bool EstaCompletada { get; private set; }
    public Guid UsuarioId { get; private set; }
    public Usuario Usuario { get; private set; } = null!;
    public DateTime FechaCreacionUtc { get; private set; }
    public DateTime? FechaActualizacionUtc { get; private set; }

    private TodoItem() { }

    public TodoItem(string titulo, string? descripcion, Guid usuarioId)
    {
        Id = Guid.NewGuid();
        Titulo = titulo.Trim();
        Descripcion = descripcion?.Trim();
        EstaCompletada = false;
        UsuarioId = usuarioId;
        FechaCreacionUtc = DateTime.UtcNow;
    }

    public void Actualizar(string titulo, string? descripcion)
    {
        Titulo = titulo.Trim();
        Descripcion = descripcion?.Trim();
        FechaActualizacionUtc = DateTime.UtcNow;
    }

    public void AlternarEstado()
    {
        EstaCompletada = !EstaCompletada;
        FechaActualizacionUtc = DateTime.UtcNow;
    }
}
