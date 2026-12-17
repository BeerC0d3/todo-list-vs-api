using MediatR;
using Microsoft.EntityFrameworkCore;
using TodoSlice.Api.Common.Auth;
using TodoSlice.Api.Common.Endpoints;
using TodoSlice.Api.Common.Results;
using TodoSlice.Api.Infrastructure;

namespace TodoSlice.Api.Features.Usuarios;

public static class AlternarEstadoUsuario
{
    public sealed record Command(Guid Id) : IRequest<Result<Response>>;

    public sealed record Response(
        Guid Id,
        bool Activo,
        DateTime? FechaActualizacionUtc);

    public sealed class Handler(AppDbContext dbContext, ICurrentUser currentUser)
        : IRequestHandler<Command, Result<Response>>
    {
        public async Task<Result<Response>> Handle(Command request, CancellationToken cancellationToken)
        {
            var usuario = await dbContext.Usuarios
                .FirstOrDefaultAsync(u => u.Id == request.Id, cancellationToken);

            if (usuario is null)
            {
                return Error.NotFound(
                    "Usuarios.NoEncontrado",
                    $"No se encontró el usuario con Id '{request.Id}'.");
            }

            if (usuario.Id == currentUser.UserId && usuario.Activo)
            {
                return Error.Conflict(
                    "Usuarios.AutoDesactivacionNoPermitida",
                    "No puede desactivar su propia cuenta de usuario.");
            }

            usuario.AlternarEstado();

            if (!usuario.Activo)
            {
                var nowUtc = DateTime.UtcNow;
                var activeTokens = await dbContext.RefreshTokens
                    .Where(rt =>
                        rt.UsuarioId == usuario.Id &&
                        rt.RevocadoEnUtc == null &&
                        rt.ExpiraEnUtc > nowUtc)
                    .ToListAsync(cancellationToken);

                foreach (var token in activeTokens)
                {
                    token.Revocar();
                }
            }

            await dbContext.SaveChangesAsync(cancellationToken);

            return new Response(
                usuario.Id,
                usuario.Activo,
                usuario.FechaActualizacionUtc);
        }
    }

    public sealed class Endpoint : IEndpoint
    {
        public void MapEndpoint(IEndpointRouteBuilder app)
        {
            app.MapPatch("/api/admin/usuarios/{id:guid}/estado", async (
                Guid id,
                ISender sender,
                CancellationToken cancellationToken) =>
            {
                var result = await sender.Send(new Command(id), cancellationToken);

                return result.Match(
                    value => Results.Ok(value),
                    failure => failure.ToProblemDetails());
            })
            .RequirePermission(Permissions.Users.Manage)
            .WithTags("Usuarios")
            .WithName("AlternarEstadoUsuario");
        }
    }
}
