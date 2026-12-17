# Arquitectura de `TodoSlice.Api`

`TodoSlice.Api` es una Web API en **.NET 9** diseñada bajo **Vertical Slice Architecture (VSA)**, combinando el patrón **`Result<T>`**, **PostgreSQL** con **Entity Framework Core**, autenticación **JWT + Refresh Tokens con rotación**, y autorización granular basada en **Claims y Policies dinámicas**.

---

## 1. Flujo de una petición HTTP

```text
+-------------------+
|   Cliente HTTP    |
+---------+---------+
          |  HTTP Request (Authorization: Bearer <JWT>)
          v
+-------------------+
| GlobalException   |  (Solo captura excepciones técnicas no controladas -> 500 ProblemDetails)
|     Handler       |
+---------+---------+
          |
          v
+-------------------+
|  Minimal API      |  Registrado automáticamente vía IEndpoint + EndpointExtensions
|    Endpoint       |
+---------+---------+
          |
          v
+-------------------+
|  Auth Middleware  |  1. JwtBearer valida firma, emisor, audiencia y expiración.
| PermissionPolicy  |  2. PermissionPolicyProvider crea la Policy dinámica para el permiso.
|                   |  3. PermissionAuthorizationHandler valida el claim "permission".
+---------+---------+
          |  (401 si no autenticado / 403 si falta el permiso)
          v
+-------------------+
|     MediatR       |  ISender.Send(Command / Query)
+---------+---------+
          |
          v
+-------------------+
| ValidationBehavior|  Ejecuta FluentValidation para el Request.
|  (Pipeline)       |  Si falla -> retorna Result<T>.ValidationFailure(...) sin lanzar excepción.
+---------+---------+
          |
          v
+-------------------+
|  Slice Handler    |  Reglas de negocio, pertenencia (ICurrentUser) y acceso a datos.
+---------+---------+
          |
          v
+-------------------+
|    PostgreSQL     |  AppDbContext (EF Core + Npgsql, AsNoTracking en lecturas, ILike, paginación)
+---------+---------+
          |
          v
+-------------------+
|    Result<T>      |  Éxito -> 200 OK / 201 Created / 204 NoContent
|  ResultExtensions |  Fallo -> ProblemDetails (400 / 401 / 403 / 404 / 409)
+---------+---------+
          |
          v
+-------------------+
|  HTTP Response    |
+-------------------+
```

---

## 2. Estructura de carpetas

```text
TodoSlice.Api/
├── Common/          # Infraestructura transversal reutilizable por todos los slices
│   ├── Auth/        # Contratos e infraestructura de permisos (Permissions, Policies, ICurrentUser, JwtOptions)
│   ├── Behaviors/   # Pipeline behaviors de MediatR (ValidationBehavior)
│   ├── Endpoints/   # IEndpoint y auto-registro por reflexión (EndpointExtensions)
│   ├── Exceptions/  # GlobalExceptionHandler para errores técnicos 500
│   ├── Models/      # Modelos compartidos de consulta (PaginatedList<T>)
│   └── Results/     # Error, ErrorType, Result, Result<T> y ResultExtensions (ProblemDetails)
├── Domain/          # Entidades de dominio con encapsulamiento y comportamiento propio
├── Infrastructure/  # Implementaciones técnicas acopladas a frameworks/BD
│   ├── Auth/        # JwtTokenGenerator y CurrentUser (IHttpContextAccessor)
│   ├── Configurations/ # Fluent API de EF Core para PostgreSQL (índices, FK, restricciones)
│   ├── Seed/        # DatabaseSeeder idempotente (permisos, roles de sistema, admin inicial)
│   └── AppDbContext.cs
├── Features/        # Vertical Slices organizados por capacidad de negocio
│   ├── Auth/        # Registro, Login, Refresh con rotación, Revocación + Shared/
│   ├── Roles/       # Catálogo de permisos y CRUD de roles + asignación de permisos
│   ├── Usuarios/    # Perfil propio (/me) y administración de usuarios (/api/admin/usuarios)
│   └── Todos/       # CRUD de tareas propias y vista administrativa (/api/admin/todos)
└── Program.cs       # Composición limpia de DI y orden del pipeline HTTP
```

---

## 3. Regla: dónde compartir código común entre slices

En Vertical Slice Architecture se evita crear capas genéricas artificiales (como repositorios o servicios CRUD globales) que acoplen slices independientes. Cuando realmente exista lógica compartida, sigue esta regla de ubicación estricta:

1. **`Features/[Modulo]/Shared/`** — *Alcance de módulo*  
   Código reutilizado únicamente por dos o más slices del **mismo módulo** (por ejemplo, `Features/Auth/Shared/RefreshTokenHelper.cs` y `AuthResponse`). Nunca debe ser importado por otro módulo.
2. **`Domain/`** — *Alcance de negocio*  
   Invariantes, transiciones de estado y reglas intrínsecas de una entidad (por ejemplo, `Usuario.AlternarEstado()`, `RefreshToken.Revocar(...)`, `TodoItem.Actualizar(...)`).
3. **`Common/`** — *Alcance transversal (agnóstico al negocio)*  
   Primitivas técnicas que cualquier slice puede necesitar: `Result<T>`, `PaginatedList<T>`, `IEndpoint`, `ICurrentUser`, constantes de `Permissions` y pipeline behaviors de MediatR.

> **Principio guía:** Duplicar un DTO pequeño entre dos slices suele ser mejor que acoplarlos innecesariamente. Solo extrae código cuando la regla compartida represente una fuente única de verdad real.

---

## 4. Seguridad: `PermissionPolicyProvider`, `ICurrentUser` y revocación de `RefreshToken`

- **`PermissionPolicyProvider` + `PermissionAuthorizationHandler`:**  
  En lugar de registrar manualmente una policy por cada permiso en `Program.cs`, `PermissionPolicyProvider` (Singleton) intercepta cualquier nombre de policy solicitado vía `.RequirePermission("recurso:accion")` y construye dinámicamente una `AuthorizationPolicy` que exige usuario autenticado y un `PermissionRequirement`. Luego, `PermissionAuthorizationHandler` (Scoped) verifica que el JWT incluya el claim `"permission"` correspondiente.
- **`ICurrentUser`:**  
  Expone `UserId`, `Email`, `Role`, `Permissions` y `HasPermission(string)` leyendo `HttpContext.User` mediante `IHttpContextAccessor`. Los handlers de `Features/Todos/` y `Features/Usuarios/` lo usan para validar pertenencia de recursos sin acoplarse a `HttpContext`.
- **Revocación proactiva de `RefreshToken`:**  
  Los Access Tokens son *stateless* y de vida corta (15–30 min), mientras que los Refresh Tokens se almacenan en PostgreSQL (solo su hash SHA-256) y se rotan en cada `POST /api/auth/refresh`. Para asegurar que los cambios de seguridad surtan efecto de inmediato al renovar sesión, la API revoca automáticamente todos los `RefreshToken` activos afectados cuando:
  1. Se modifican los permisos de un rol (`PUT /api/roles/{id}/permisos`) → se revocan los tokens de todos los usuarios con ese rol.
  2. Se cambia el rol de un usuario (`PATCH /api/admin/usuarios/{id}/rol`) → se revocan los tokens activos de ese usuario.
  3. Se desactiva la cuenta de un usuario (`PATCH /api/admin/usuarios/{id}/estado`) → se revocan todos sus tokens activos (y además `login`/`refresh` rechazan cuentas con `Activo == false`).

---

## 5. Checklist: Cómo agregar un nuevo Vertical Slice con su permiso en 4 pasos

1. **Definir el permiso en `Common/Auth/Permissions.cs`:**  
   Agrega la constante `recurso:accion` y su `PermissionDefinition` dentro de `Definitions`. Al reiniciar la API, `DatabaseSeeder` lo insertará en PostgreSQL de forma idempotente y lo asignará automáticamente al rol `Admin`.
2. **Crear el archivo del slice en `Features/[Modulo]/NombreAccion.cs`:**  
   Define una clase `public static class NombreAccion` con su `Command`/`Query` (`IRequest<Result<T>>`), `Response` (DTO), `Validator` (`AbstractValidator<T>`, si aplica) y `Handler` (`IRequestHandler<,>`).
3. **Mapear el endpoint interno implementando `IEndpoint`:**  
   Dentro de la misma clase del slice, agrega `public sealed class Endpoint : IEndpoint` con la ruta, `.RequirePermission(Permissions.TuModulo.TuAccion)` y traducción con `result.Match(..., failure => failure.ToProblemDetails())`. `EndpointExtensions`, MediatR y FluentValidation lo descubrirán automáticamente por reflexión sin tocar `Program.cs`.
4. **Probar y documentar:**  
   Agrega la solicitud de prueba en `TodoSlice.Api/TodoSlice.Api.http` y ejecuta `dotnet build` para verificar compilación limpia.
