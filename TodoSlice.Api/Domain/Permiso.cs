namespace TodoSlice.Api.Domain;

public sealed class Permiso
{
    public Guid Id { get; private set; }
    public string Codigo { get; private set; } = string.Empty;
    public string? Descripcion { get; private set; }
    public string Modulo { get; private set; } = string.Empty;

    public ICollection<RolPermiso> RolPermisos { get; private set; } = new List<RolPermiso>();

    private Permiso() { }

    public Permiso(string codigo, string modulo, string? descripcion = null)
    {
        Id = Guid.NewGuid();
        Codigo = codigo.Trim().ToLowerInvariant();
        Modulo = modulo.Trim();
        Descripcion = descripcion?.Trim();
    }
}
