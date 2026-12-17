using MediatR;
using Microsoft.EntityFrameworkCore;
using TodoSlice.Api.Common.Auth;
using TodoSlice.Api.Common.Endpoints;
using TodoSlice.Api.Common.Results;
using TodoSlice.Api.Infrastructure;

namespace TodoSlice.Api.Features.Roles;

public static class ListarRoles
{
    public sealed record Query : IRequest<Result<IReadOnlyList<RolItemResponse>>>;

    public sealed record RolItemResponse(
        Guid Id,
        string Nombre,
        string? Descripcion,
        bool EsSistema,
        DateTime FechaCreacionUtc,
        int CantidadUsuarios,
        IReadOnlyList<string> Permisos);

    public sealed class Handler(AppDbContext dbContext)
        : IRequestHandler<Query, Result<IReadOnlyList<RolItemResponse>>>
    {
        public async Task<Result<IReadOnlyList<RolItemResponse>>> Handle(
            Query request,
            CancellationToken cancellationToken)
        {
            var roles = await dbContext.Roles
                .AsNoTracking()
                .OrderBy(r => r.Nombre)
                .Select(r => new RolItemResponse(
                    r.Id,
                    r.Nombre,
                    r.Descripcion,
                    r.EsSistema,
                    r.FechaCreacionUtc,
                    r.Usuarios.Count,
                    r.RolPermisos
                        .OrderBy(rp => rp.Permiso.Codigo)
                        .Select(rp => rp.Permiso.Codigo)
                        .ToList()))
                .ToListAsync(cancellationToken);

            return roles;
        }
    }

    public sealed class Endpoint : IEndpoint
    {
        public void MapEndpoint(IEndpointRouteBuilder app)
        {
            app.MapGet("/api/roles", async (ISender sender, CancellationToken cancellationToken) =>
            {
                var result = await sender.Send(new Query(), cancellationToken);

                return result.Match(
                    value => Results.Ok(value),
                    failure => failure.ToProblemDetails());
            })
            .RequirePermission(Permissions.Roles.Manage)
            .WithTags("Roles")
            .WithName("ListarRoles");
        }
    }
}
