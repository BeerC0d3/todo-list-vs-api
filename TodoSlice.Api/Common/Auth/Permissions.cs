namespace TodoSlice.Api.Common.Auth;

public sealed record PermissionDefinition(string Codigo, string Modulo, string Descripcion);

public static class Permissions
{
    public static class Todos
    {
        public const string Read = "todos:leer";
        public const string Create = "todos:crear";
        public const string Update = "todos:actualizar";
        public const string Delete = "todos:eliminar";
        public const string ReadAll = "todos:leer-todos";
    }

    public static class Roles
    {
        public const string Manage = "roles:gestionar";
    }

    public static class Users
    {
        public const string Read = "usuarios:leer";
        public const string Manage = "usuarios:gestionar";
    }

    private static readonly IReadOnlyList<PermissionDefinition> Definitions =
    [
        new(Todos.Read, "Todos", "Permite leer las tareas propias."),
        new(Todos.Create, "Todos", "Permite crear nuevas tareas."),
        new(Todos.Update, "Todos", "Permite actualizar tareas."),
        new(Todos.Delete, "Todos", "Permite eliminar tareas."),
        new(Todos.ReadAll, "Todos", "Permite leer las tareas de todos los usuarios."),
        new(Roles.Manage, "Roles", "Permite gestionar roles y sus permisos."),
        new(Users.Read, "Usuarios", "Permite consultar el listado y detalle de usuarios."),
        new(Users.Manage, "Usuarios", "Permite gestionar usuarios, roles asignados y su estado.")
    ];

    public static IReadOnlyList<string> All() =>
        Definitions.Select(d => d.Codigo).ToList();

    public static IReadOnlyList<PermissionDefinition> AllDefinitions() => Definitions;
}
