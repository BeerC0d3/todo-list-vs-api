using MediatR;
using Microsoft.EntityFrameworkCore;
using TodoSlice.Api.Common.Auth;
using TodoSlice.Api.Common.Endpoints;
using TodoSlice.Api.Common.Results;
using TodoSlice.Api.Infrastructure;

namespace TodoSlice.Api.Features.Roles;

public static class EliminarRol
{
    public sealed record Command(Guid Id) : IRequest<Result>;

    public sealed class Handler(AppDbContext dbContext) : IRequestHandler<Command, Result>
    {
        public async Task<Result> Handle(Command request, CancellationToken cancellationToken)
        {
            var rol = await dbContext.Roles
                .FirstOrDefaultAsync(r => r.Id == request.Id, cancellationToken);

            if (rol is null)
            {
                return Error.NotFound(
                    "Roles.NoEncontrado",
                    $"No se encontró el rol con Id '{request.Id}'.");
            }

            if (rol.EsSistema)
            {
                return Error.Conflict(
                    "Roles.RolSistemaNoEliminable",
                    $"No se puede eliminar el rol del sistema '{rol.Nombre}'.");
            }

            var tieneUsuarios = await dbContext.Usuarios
                .AnyAsync(u => u.RolId == rol.Id, cancellationToken);

            if (tieneUsuarios)
            {
                return Error.Conflict(
                    "Roles.TieneUsuariosAsignados",
                    "No se puede eliminar el rol porque tiene usuarios asignados.");
            }

            dbContext.Roles.Remove(rol);
            await dbContext.SaveChangesAsync(cancellationToken);

            return Result.Success();
        }
    }

    public sealed class Endpoint : IEndpoint
    {
        public void MapEndpoint(IEndpointRouteBuilder app)
        {
            app.MapDelete("/api/roles/{id:guid}", async (
                Guid id,
                ISender sender,
                CancellationToken cancellationToken) =>
            {
                var result = await sender.Send(new Command(id), cancellationToken);

                return result.Match(
                    () => Results.NoContent(),
                    failure => failure.ToProblemDetails());
            })
            .RequirePermission(Permissions.Roles.Manage)
            .WithTags("Roles")
            .WithName("EliminarRol");
        }
    }
}
