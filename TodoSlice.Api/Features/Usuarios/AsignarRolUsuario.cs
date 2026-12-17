using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using TodoSlice.Api.Common.Auth;
using TodoSlice.Api.Common.Endpoints;
using TodoSlice.Api.Common.Results;
using TodoSlice.Api.Infrastructure;

namespace TodoSlice.Api.Features.Usuarios;

public static class AsignarRolUsuario
{
    public sealed record Request(Guid RolId);

    public sealed record Command(Guid UsuarioId, Guid RolId) : IRequest<Result<Response>>;

    public sealed record Response(
        Guid UsuarioId,
        Guid RolId,
        string RolNombre,
        DateTime? FechaActualizacionUtc);

    public sealed class Validator : AbstractValidator<Command>
    {
        public Validator()
        {
            RuleFor(x => x.UsuarioId)
                .NotEmpty().WithMessage("El identificador del usuario es obligatorio.");

            RuleFor(x => x.RolId)
                .NotEmpty().WithMessage("El identificador del rol es obligatorio.");
        }
    }

    public sealed class Handler(AppDbContext dbContext) : IRequestHandler<Command, Result<Response>>
    {
        public async Task<Result<Response>> Handle(Command request, CancellationToken cancellationToken)
        {
            var usuario = await dbContext.Usuarios
                .FirstOrDefaultAsync(u => u.Id == request.UsuarioId, cancellationToken);

            if (usuario is null)
            {
                return Error.NotFound(
                    "Usuarios.NoEncontrado",
                    $"No se encontró el usuario con Id '{request.UsuarioId}'.");
            }

            var rol = await dbContext.Roles
                .AsNoTracking()
                .FirstOrDefaultAsync(r => r.Id == request.RolId, cancellationToken);

            if (rol is null)
            {
                return Error.NotFound(
                    "Roles.NoEncontrado",
                    $"No se encontró el rol con Id '{request.RolId}'.");
            }

            usuario.AsignarRol(rol.Id);

            // Revocar todos los refresh tokens activos del usuario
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

            await dbContext.SaveChangesAsync(cancellationToken);

            return new Response(
                usuario.Id,
                rol.Id,
                rol.Nombre,
                usuario.FechaActualizacionUtc);
        }
    }

    public sealed class Endpoint : IEndpoint
    {
        public void MapEndpoint(IEndpointRouteBuilder app)
        {
            app.MapPatch("/api/admin/usuarios/{id:guid}/rol", async (
                Guid id,
                Request request,
                ISender sender,
                CancellationToken cancellationToken) =>
            {
                var command = new Command(id, request.RolId);
                var result = await sender.Send(command, cancellationToken);

                return result.Match(
                    value => Results.Ok(value),
                    failure => failure.ToProblemDetails());
            })
            .RequirePermission(Permissions.Users.Manage)
            .WithTags("Usuarios")
            .WithName("AsignarRolUsuario");
        }
    }
}
