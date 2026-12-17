using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using TodoSlice.Api.Common.Auth;
using TodoSlice.Api.Common.Endpoints;
using TodoSlice.Api.Common.Results;
using TodoSlice.Api.Infrastructure;

namespace TodoSlice.Api.Features.Usuarios;

public static class ActualizarUsuario
{
    public sealed record Request(string Nombre, string Email);

    public sealed record Command(Guid Id, string Nombre, string Email) : IRequest<Result<Response>>;

    public sealed record Response(
        Guid Id,
        string Nombre,
        string Email,
        bool Activo,
        Guid RolId,
        DateTime FechaCreacionUtc,
        DateTime? FechaActualizacionUtc);

    public sealed class Validator : AbstractValidator<Command>
    {
        public Validator()
        {
            RuleFor(x => x.Id)
                .NotEmpty().WithMessage("El identificador del usuario es obligatorio.");

            RuleFor(x => x.Nombre)
                .NotEmpty().WithMessage("El nombre es obligatorio.")
                .MaximumLength(100).WithMessage("El nombre no puede superar los 100 caracteres.");

            RuleFor(x => x.Email)
                .NotEmpty().WithMessage("El correo electrónico es obligatorio.")
                .EmailAddress().WithMessage("El formato del correo electrónico no es válido.")
                .MaximumLength(256).WithMessage("El correo electrónico no puede superar los 256 caracteres.");
        }
    }

    public sealed class Handler(AppDbContext dbContext) : IRequestHandler<Command, Result<Response>>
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

            var normalizedEmail = request.Email.Trim().ToLowerInvariant();
            var emailDuplicado = await dbContext.Usuarios
                .AnyAsync(u => u.Id != usuario.Id && u.Email == normalizedEmail, cancellationToken);

            if (emailDuplicado)
            {
                return Error.Conflict(
                    "Usuarios.EmailDuplicado",
                    $"Ya existe otro usuario registrado con el correo '{normalizedEmail}'.");
            }

            usuario.ActualizarPerfil(request.Nombre, normalizedEmail);
            await dbContext.SaveChangesAsync(cancellationToken);

            return new Response(
                usuario.Id,
                usuario.Nombre,
                usuario.Email,
                usuario.Activo,
                usuario.RolId,
                usuario.FechaCreacionUtc,
                usuario.FechaActualizacionUtc);
        }
    }

    public sealed class Endpoint : IEndpoint
    {
        public void MapEndpoint(IEndpointRouteBuilder app)
        {
            app.MapPut("/api/admin/usuarios/{id:guid}", async (
                Guid id,
                Request request,
                ISender sender,
                CancellationToken cancellationToken) =>
            {
                var command = new Command(id, request.Nombre, request.Email);
                var result = await sender.Send(command, cancellationToken);

                return result.Match(
                    value => Results.Ok(value),
                    failure => failure.ToProblemDetails());
            })
            .RequirePermission(Permissions.Users.Manage)
            .WithTags("Usuarios")
            .WithName("ActualizarUsuario");
        }
    }
}
