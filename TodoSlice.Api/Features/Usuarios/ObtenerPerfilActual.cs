using MediatR;
using Microsoft.EntityFrameworkCore;
using TodoSlice.Api.Common.Auth;
using TodoSlice.Api.Common.Endpoints;
using TodoSlice.Api.Common.Results;
using TodoSlice.Api.Infrastructure;

namespace TodoSlice.Api.Features.Usuarios;

public static class ObtenerPerfilActual
{
    public sealed record Query : IRequest<Result<Response>>;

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

    public sealed class Handler(AppDbContext dbContext, ICurrentUser currentUser)
        : IRequestHandler<Query, Result<Response>>
    {
        public async Task<Result<Response>> Handle(Query request, CancellationToken cancellationToken)
        {
            var usuario = await dbContext.Usuarios
                .AsNoTracking()
                .Where(u => u.Id == currentUser.UserId)
                .Select(u => new
                {
                    u.Id,
                    u.Nombre,
                    u.Email,
                    u.Activo,
                    u.RolId,
                    RolNombre = u.Rol.Nombre,
                    u.FechaCreacionUtc,
                    u.FechaActualizacionUtc
                })
                .FirstOrDefaultAsync(cancellationToken);

            if (usuario is null)
            {
                return Error.NotFound(
                    "Usuarios.NoEncontrado",
                    "No se encontró el perfil del usuario autenticado.");
            }

            var permisos = currentUser.Permissions
                .OrderBy(p => p, StringComparer.OrdinalIgnoreCase)
                .ToList();

            return new Response(
                usuario.Id,
                usuario.Nombre,
                usuario.Email,
                usuario.Activo,
                usuario.RolId,
                usuario.RolNombre,
                permisos,
                usuario.FechaCreacionUtc,
                usuario.FechaActualizacionUtc);
        }
    }

    public sealed class Endpoint : IEndpoint
    {
        public void MapEndpoint(IEndpointRouteBuilder app)
        {
            app.MapGet("/api/usuarios/me", async (ISender sender, CancellationToken cancellationToken) =>
            {
                var result = await sender.Send(new Query(), cancellationToken);

                return result.Match(
                    value => Results.Ok(value),
                    failure => failure.ToProblemDetails());
            })
            .RequireAuthorization()
            .WithTags("Usuarios")
            .WithName("ObtenerPerfilActual");
        }
    }
}
