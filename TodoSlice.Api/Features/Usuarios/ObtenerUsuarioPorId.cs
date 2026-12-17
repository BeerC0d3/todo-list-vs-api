using MediatR;
using Microsoft.EntityFrameworkCore;
using TodoSlice.Api.Common.Auth;
using TodoSlice.Api.Common.Endpoints;
using TodoSlice.Api.Common.Results;
using TodoSlice.Api.Infrastructure;

namespace TodoSlice.Api.Features.Usuarios;

public static class ObtenerUsuarioPorId
{
    public sealed record Query(Guid Id) : IRequest<Result<Response>>;

    public sealed record Response(
        Guid Id,
        string Nombre,
        string Email,
        bool Activo,
        Guid RolId,
        string RolNombre,
        IReadOnlyList<string> Permisos,
        DateTime FechaCreacionUtc,
        DateTime? FechaActualizacionUtc);

    public sealed class Handler(AppDbContext dbContext) : IRequestHandler<Query, Result<Response>>
    {
        public async Task<Result<Response>> Handle(Query request, CancellationToken cancellationToken)
        {
            var usuario = await dbContext.Usuarios
                .AsNoTracking()
                .Where(u => u.Id == request.Id)
                .Select(u => new Response(
                    u.Id,
                    u.Nombre,
                    u.Email,
                    u.Activo,
                    u.RolId,
                    u.Rol.Nombre,
                    u.Rol.RolPermisos
                        .OrderBy(rp => rp.Permiso.Codigo)
                        .Select(rp => rp.Permiso.Codigo)
                        .ToList(),
                    u.FechaCreacionUtc,
                    u.FechaActualizacionUtc))
                .FirstOrDefaultAsync(cancellationToken);

            if (usuario is null)
            {
                return Error.NotFound(
                    "Usuarios.NoEncontrado",
                    $"No se encontró el usuario con Id '{request.Id}'.");
            }

            return usuario;
        }
    }

    public sealed class Endpoint : IEndpoint
    {
        public void MapEndpoint(IEndpointRouteBuilder app)
        {
            app.MapGet("/api/admin/usuarios/{id:guid}", async (
                Guid id,
                ISender sender,
                CancellationToken cancellationToken) =>
            {
                var result = await sender.Send(new Query(id), cancellationToken);

                return result.Match(
                    value => Results.Ok(value),
                    failure => failure.ToProblemDetails());
            })
            .RequirePermission(Permissions.Users.Read)
            .WithTags("Usuarios")
            .WithName("ObtenerUsuarioPorId");
        }
    }
}
