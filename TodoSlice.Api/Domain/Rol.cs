namespace TodoSlice.Api.Domain;

public sealed class Rol
{
    public Guid Id { get; private set; }
    public string Nombre { get; private set; } = string.Empty;
    public string? Descripcion { get; private set; }
    public bool EsSistema { get; private set; }
    public DateTime FechaCreacionUtc { get; private set; }

    public ICollection<Usuario> Usuarios { get; private set; } = new List<Usuario>();
    public ICollection<RolPermiso> RolPermisos { get; private set; } = new List<RolPermiso>();

    private Rol() { }

    public Rol(string nombre, string? descripcion = null, bool esSistema = false)
    {
        Id = Guid.NewGuid();
        Nombre = nombre.Trim();
        Descripcion = descripcion?.Trim();
        EsSistema = esSistema;
        FechaCreacionUtc = DateTime.UtcNow;
    }

    public void Actualizar(string nombre, string? descripcion)
    {
        Nombre = nombre.Trim();
        Descripcion = descripcion?.Trim();
    }
}
