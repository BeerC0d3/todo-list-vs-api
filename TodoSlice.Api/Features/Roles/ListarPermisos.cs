using MediatR;
using Microsoft.EntityFrameworkCore;
using TodoSlice.Api.Common.Auth;
using TodoSlice.Api.Common.Endpoints;
using TodoSlice.Api.Common.Results;
using TodoSlice.Api.Infrastructure;

namespace TodoSlice.Api.Features.Roles;

public static class ListarPermisos
{
    public sealed record Query : IRequest<Result<IReadOnlyList<PermisosPorModuloResponse>>>;

    public sealed record PermisoItemResponse(Guid Id, string Codigo, string? Descripcion);

    public sealed record PermisosPorModuloResponse(string Modulo, IReadOnlyList<PermisoItemResponse> Permisos);

    public sealed class Handler(AppDbContext dbContext)
        : IRequestHandler<Query, Result<IReadOnlyList<PermisosPorModuloResponse>>>
    {
        public async Task<Result<IReadOnlyList<PermisosPorModuloResponse>>> Handle(
            Query request,
            CancellationToken cancellationToken)
        {
            var permisos = await dbContext.Permisos
                .AsNoTracking()
                .OrderBy(p => p.Modulo)
                .ThenBy(p => p.Codigo)
                .Select(p => new { p.Id, p.Codigo, p.Descripcion, p.Modulo })
                .ToListAsync(cancellationToken);

            var agrupados = permisos
                .GroupBy(p => p.Modulo)
                .Select(g => new PermisosPorModuloResponse(
                    g.Key,
                    g.Select(p => new PermisoItemResponse(p.Id, p.Codigo, p.Descripcion)).ToList()))
                .ToList();

            return agrupados;
        }
    }

    public sealed class Endpoint : IEndpoint
    {
        public void MapEndpoint(IEndpointRouteBuilder app)
        {
            app.MapGet("/api/permisos", async (ISender sender, CancellationToken cancellationToken) =>
            {
                var result = await sender.Send(new Query(), cancellationToken);

                return result.Match(
                    value => Results.Ok(value),
                    failure => failure.ToProblemDetails());
            })
            .RequirePermission(Permissions.Roles.Manage)
            .WithTags("Roles")
            .WithName("ListarPermisos");
        }
    }
}
