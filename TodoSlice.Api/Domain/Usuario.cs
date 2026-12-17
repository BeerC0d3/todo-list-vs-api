namespace TodoSlice.Api.Domain;

public sealed class Usuario
{
    public Guid Id { get; private set; }
    public string Nombre { get; private set; } = string.Empty;
    public string Email { get; private set; } = string.Empty;
    public string PasswordHash { get; private set; } = string.Empty;
    public bool Activo { get; private set; } = true;
    public Guid RolId { get; private set; }
    public Rol Rol { get; private set; } = null!;
    public DateTime FechaCreacionUtc { get; private set; }
    public DateTime? FechaActualizacionUtc { get; private set; }

    public ICollection<RefreshToken> RefreshTokens { get; private set; } = new List<RefreshToken>();
    public ICollection<TodoItem> TodoItems { get; private set; } = new List<TodoItem>();

    private Usuario() { }

    public Usuario(string nombre, string email, string passwordHash, Guid rolId, bool activo = true)
    {
        Id = Guid.NewGuid();
        Nombre = nombre.Trim();
        Email = email.Trim().ToLowerInvariant();
        PasswordHash = passwordHash;
        RolId = rolId;
        Activo = activo;
        FechaCreacionUtc = DateTime.UtcNow;
    }

    public void ActualizarPerfil(string nombre, string email)
    {
        Nombre = nombre.Trim();
        Email = email.Trim().ToLowerInvariant();
        FechaActualizacionUtc = DateTime.UtcNow;
    }

    public void AsignarRol(Guid rolId)
    {
        RolId = rolId;
        FechaActualizacionUtc = DateTime.UtcNow;
    }

    public void AlternarEstado()
    {
        Activo = !Activo;
        FechaActualizacionUtc = DateTime.UtcNow;
    }
}
