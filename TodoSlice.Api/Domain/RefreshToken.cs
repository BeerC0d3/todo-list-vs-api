namespace TodoSlice.Api.Domain;

public sealed class RefreshToken
{
    public Guid Id { get; private set; }
    public string TokenHash { get; private set; } = string.Empty;
    public Guid UsuarioId { get; private set; }
    public Usuario Usuario { get; private set; } = null!;
    public DateTime ExpiraEnUtc { get; private set; }
    public DateTime CreadoEnUtc { get; private set; }
    public DateTime? RevocadoEnUtc { get; private set; }
    public string? ReemplazadoPorTokenHash { get; private set; }

    public bool EstaExpirado => DateTime.UtcNow >= ExpiraEnUtc;
    public bool EstaRevocado => RevocadoEnUtc is not null;
    public bool EstaActivo => !EstaRevocado && !EstaExpirado;

    private RefreshToken() { }

    public RefreshToken(string tokenHash, Guid usuarioId, DateTime expiraEnUtc)
    {
        Id = Guid.NewGuid();
        TokenHash = tokenHash;
        UsuarioId = usuarioId;
        ExpiraEnUtc = expiraEnUtc;
        CreadoEnUtc = DateTime.UtcNow;
    }

    public void Revocar(string? reemplazadoPorHash = null)
    {
        RevocadoEnUtc = DateTime.UtcNow;
        ReemplazadoPorTokenHash = reemplazadoPorHash;
    }
}
