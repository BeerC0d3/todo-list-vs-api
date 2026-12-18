using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using TodoSlice.Api.Common.Auth;
using TodoSlice.Api.Common.Endpoints;
using TodoSlice.Api.Common.Results;
using TodoSlice.Api.Domain;
using TodoSlice.Api.Infrastructure;

namespace TodoSlice.Api.Features.Usuarios;

public static class CrearUsuario
{
    public sealed record Command(
        string Nombre,
        string Email,
        string Password,
        Guid RolId,
        bool Activo = true) : IRequest<Result<Response>>;

    public sealed record Response(
        Guid Id,
        string Nombre,
        string Email,
        bool Activo,
        Guid RolId,
        string RolNombre,
        DateTime FechaCreacionUtc);

    public sealed class Validator : AbstractValidator<Command>
    {
        public Validator()
        {
            RuleFor(x => x.Nombre)
                .NotEmpty().WithMessage("El nombre es obligatorio.")
                .MaximumLength(100).WithMessage("El nombre no puede superar los 100 caracteres.");

            RuleFor(x => x.Email)
                .NotEmpty().WithMessage("El correo electrónico es obligatorio.")
                .EmailAddress().WithMessage("El formato del correo electrónico no es válido.")
                .MaximumLength(256).WithMessage("El correo electrónico no puede superar los 256 caracteres.");

            RuleFor(x => x.Password)
                .NotEmpty().WithMessage("La contraseña es obligatoria.")
                .MinimumLength(8).WithMessage("La contraseña debe tener al menos 8 caracteres.")
                .MaximumLength(100).WithMessage("La contraseña no puede superar los 100 caracteres.");

            RuleFor(x => x.RolId)
                .NotEmpty().WithMessage("El rol es obligatorio.");
        }
    }

    public sealed class Handler(AppDbContext dbContext) : IRequestHandler<Command, Result<Response>>
    {
        public async Task<Result<Response>> Handle(Command request, CancellationToken cancellationToken)
        {
            var normalizedEmail = request.Email.Trim().ToLowerInvariant();

            var emailExists = await dbContext.Usuarios
                .AnyAsync(u => u.Email == normalizedEmail, cancellationToken);

            if (emailExists)
            {
                return Error.Conflict(
                    "Usuarios.EmailDuplicado",
                    $"Ya existe un usuario registrado con el correo '{normalizedEmail}'.");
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

            var passwordHash = BCrypt.Net.BCrypt.HashPassword(request.Password);
            var usuario = new Usuario(
                request.Nombre,
                normalizedEmail,
                passwordHash,
                rol.Id,
                request.Activo);

            dbContext.Usuarios.Add(usuario);
            await dbContext.SaveChangesAsync(cancellationToken);

            return new Response(
                usuario.Id,
                usuario.Nombre,
                usuario.Email,
                usuario.Activo,
                rol.Id,
                rol.Nombre,
                usuario.FechaCreacionUtc);
        }
    }

    public sealed class Endpoint : IEndpoint
    {
        public void MapEndpoint(IEndpointRouteBuilder app)
        {
            app.MapPost("/api/admin/usuarios", async (
                Command command,
                ISender sender,
                CancellationToken cancellationToken) =>
            {
                var result = await sender.Send(command, cancellationToken);

                return result.Match(
                    value => Results.Created($"/api/admin/usuarios/{value.Id}", value),
                    failure => failure.ToProblemDetails());
            })
            .RequirePermission(Permissions.Users.Manage)
            .WithTags("Usuarios")
            .WithName("CrearUsuario");
        }
    }
}
