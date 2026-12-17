using Microsoft.EntityFrameworkCore;
using TodoSlice.Api.Common.Auth;
using TodoSlice.Api.Domain;

namespace TodoSlice.Api.Infrastructure.Seed;

public sealed class SeedAdminOptions
{
    public const string SectionName = "SeedAdmin";

    public string Nombre { get; init; } = "Administrador";
    public string Email { get; init; } = string.Empty;
    public string Password { get; init; } = string.Empty;
}

public static class DatabaseSeeder
{
    private static readonly string[] UserRolePermissions =
    [
        Permissions.Todos.Read,
        Permissions.Todos.Create,
        Permissions.Todos.Update,
        Permissions.Todos.Delete
    ];

    public static async Task SeedAsync(
        AppDbContext dbContext,
        IConfiguration configuration,
        ILogger logger,
        CancellationToken ct = default)
    {
        await SeedPermissionsAsync(dbContext, ct);

        var allPermissions = await dbContext.Permisos.ToListAsync(ct);

        var adminRole = await EnsureSystemRoleAsync(
            dbContext,
            Roles.Admin,
            "Administrador del sistema con acceso completo.",
            allPermissions.Select(p => p.Id),
            ct);

        var userPermissionIds = allPermissions
            .Where(p => UserRolePermissions.Contains(p.Codigo, StringComparer.OrdinalIgnoreCase))
            .Select(p => p.Id);

        await EnsureSystemRoleAsync(
            dbContext,
            Roles.User,
            "Usuario estándar con permisos sobre sus propias tareas.",
            userPermissionIds,
            ct);

        await SeedAdminUserAsync(dbContext, configuration, adminRole.Id, logger, ct);
    }

    private static async Task SeedPermissionsAsync(AppDbContext dbContext, CancellationToken ct)
    {
        var existingCodes = (await dbContext.Permisos
            .Select(p => p.Codigo)
            .ToListAsync(ct))
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var missingPermissions = Permissions.AllDefinitions()
            .Where(def => !existingCodes.Contains(def.Codigo))
            .Select(def => new Permiso(def.Codigo, def.Modulo, def.Descripcion))
            .ToList();

        if (missingPermissions.Count > 0)
        {
            dbContext.Permisos.AddRange(missingPermissions);
            await dbContext.SaveChangesAsync(ct);
        }
    }

    private static async Task<Rol> EnsureSystemRoleAsync(
        AppDbContext dbContext,
        string roleName,
        string description,
        IEnumerable<Guid> permissionIds,
        CancellationToken ct)
    {
        var role = await dbContext.Roles
            .Include(r => r.RolPermisos)
            .FirstOrDefaultAsync(r => r.Nombre == roleName, ct);

        if (role is null)
        {
            role = new Rol(roleName, description, esSistema: true);
            dbContext.Roles.Add(role);
            await dbContext.SaveChangesAsync(ct);
        }

        var existingPermissionIds = role.RolPermisos
            .Select(rp => rp.PermisoId)
            .ToHashSet();

        var newAssignments = permissionIds
            .Where(id => !existingPermissionIds.Contains(id))
            .Select(id => new RolPermiso(role.Id, id))
            .ToList();

        if (newAssignments.Count > 0)
        {
            dbContext.RolPermisos.AddRange(newAssignments);
            await dbContext.SaveChangesAsync(ct);
        }

        return role;
    }

    private static async Task SeedAdminUserAsync(
        AppDbContext dbContext,
        IConfiguration configuration,
        Guid adminRoleId,
        ILogger logger,
        CancellationToken ct)
    {
        var seedAdmin = configuration.GetSection(SeedAdminOptions.SectionName).Get<SeedAdminOptions>();
        if (seedAdmin is null ||
            string.IsNullOrWhiteSpace(seedAdmin.Email) ||
            string.IsNullOrWhiteSpace(seedAdmin.Password))
        {
            logger.LogWarning("No se configuró la sección 'SeedAdmin'; se omitió la creación del usuario administrador inicial.");
            return;
        }

        var normalizedEmail = seedAdmin.Email.Trim().ToLowerInvariant();
        var exists = await dbContext.Usuarios.AnyAsync(u => u.Email == normalizedEmail, ct);
        if (exists)
        {
            return;
        }

        var passwordHash = BCrypt.Net.BCrypt.HashPassword(seedAdmin.Password);
        var adminUser = new Usuario(
            nombre: string.IsNullOrWhiteSpace(seedAdmin.Nombre) ? "Administrador" : seedAdmin.Nombre,
            email: normalizedEmail,
            passwordHash: passwordHash,
            rolId: adminRoleId,
            activo: true);

        dbContext.Usuarios.Add(adminUser);
        await dbContext.SaveChangesAsync(ct);

        logger.LogInformation("Usuario administrador inicial creado: {Email}", normalizedEmail);
    }
}
