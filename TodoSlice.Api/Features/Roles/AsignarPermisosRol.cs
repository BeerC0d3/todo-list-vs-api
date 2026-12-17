using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using TodoSlice.Api.Common.Auth;
using TodoSlice.Api.Common.Endpoints;
using TodoSlice.Api.Common.Results;
using TodoSlice.Api.Domain;
using TodoSlice.Api.Infrastructure;

namespace TodoSlice.Api.Features.Roles;

public static class AsignarPermisosRol
{
    public sealed record Request(IReadOnlyCollection<Guid> PermisoIds);

    public sealed record Command(Guid RolId, IReadOnlyCollection<Guid> PermisoIds) : IRequest<Result<Response>>;

    public sealed record Response(
        Guid RolId,
        string RolNombre,
        IReadOnlyList<string> Permisos);

    public sealed class Validator : AbstractValidator<Command>
    {
        public Validator()
        {
            RuleFor(x => x.RolId)
                .NotEmpty().WithMessage("El identificador del rol es obligatorio.");

            RuleFor(x => x.PermisoIds)
                .NotNull().WithMessage("La lista de permisos es obligatoria.");
        }
    }

    public sealed class Handler(AppDbContext dbContext) : IRequestHandler<Command, Result<Response>>
    {
        public async Task<Result<Response>> Handle(Command request, CancellationToken cancellationToken)
        {
            var rol = await dbContext.Roles
                .Include(r => r.RolPermisos)
                .FirstOrDefaultAsync(r => r.Id == request.RolId, cancellationToken);

            if (rol is null)
            {
                return Error.NotFound(
                    "Roles.NoEncontrado",
                    $"No se encontró el rol con Id '{request.RolId}'.");
            }

            var permisoIdsUnicos = request.PermisoIds.Distinct().ToList();

            var permisosValidos = await dbContext.Permisos
                .Where(p => permisoIdsUnicos.Contains(p.Id))
                .Select(p => new { p.Id, p.Codigo })
                .ToListAsync(cancellationToken);

            if (permisosValidos.Count != permisoIdsUnicos.Count)
            {
                var encontrados = permisosValidos.Select(p => p.Id).ToHashSet();
                var faltantes = permisoIdsUnicos.Where(id => !encontrados.Contains(id));

                return Error.NotFound(
                    "Roles.PermisosNoEncontrados",
                    $"Los siguientes permisos no existen: {string.Join(", ", faltantes)}.");
            }

            // Reemplazar permisos asignados al rol
            dbContext.RolPermisos.RemoveRange(rol.RolPermisos);

            var nuevosRolPermisos = permisoIdsUnicos
                .Select(permisoId => new RolPermiso(rol.Id, permisoId))
                .ToList();

            dbContext.RolPermisos.AddRange(nuevosRolPermisos);

            // Revocar refresh tokens activos de todos los usuarios con este rol
            var nowUtc = DateTime.UtcNow;
            var activeTokens = await dbContext.RefreshTokens
                .Where(rt =>
                    rt.Usuario.RolId == rol.Id &&
                    rt.RevocadoEnUtc == null &&
                    rt.ExpiraEnUtc > nowUtc)
                .ToListAsync(cancellationToken);

            foreach (var token in activeTokens)
            {
                token.Revocar();
            }

            await dbContext.SaveChangesAsync(cancellationToken);

            var codigosPermisos = permisosValidos
                .OrderBy(p => p.Codigo)
                .Select(p => p.Codigo)
                .ToList();

            return new Response(rol.Id, rol.Nombre, codigosPermisos);
        }
    }

    public sealed class Endpoint : IEndpoint
    {
        public void MapEndpoint(IEndpointRouteBuilder app)
        {
            app.MapPut("/api/roles/{id:guid}/permisos", async (
                Guid id,
                Request request,
                ISender sender,
                CancellationToken cancellationToken) =>
            {
                var command = new Command(id, request.PermisoIds);
                var result = await sender.Send(command, cancellationToken);

                return result.Match(
                    value => Results.Ok(value),
                    failure => failure.ToProblemDetails());
            })
            .RequirePermission(Permissions.Roles.Manage)
            .WithTags("Roles")
            .WithName("AsignarPermisosRol");
        }
    }
}
