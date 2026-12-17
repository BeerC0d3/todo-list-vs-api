namespace TodoSlice.Api.Domain;

public sealed class RolPermiso
{
    public Guid RolId { get; private set; }
    public Rol Rol { get; private set; } = null!;

    public Guid PermisoId { get; private set; }
    public Permiso Permiso { get; private set; } = null!;

    private RolPermiso() { }

    public RolPermiso(Guid rolId, Guid permisoId)
    {
        RolId = rolId;
        PermisoId = permisoId;
    }
}
