using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using TodoSlice.Api.Common.Auth;
using TodoSlice.Api.Common.Endpoints;
using TodoSlice.Api.Common.Results;
using TodoSlice.Api.Infrastructure;

namespace TodoSlice.Api.Features.Roles;

public static class ActualizarRol
{
    public sealed record Request(string Nombre, string? Descripcion);

    public sealed record Command(Guid Id, string Nombre, string? Descripcion) : IRequest<Result<Response>>;

    public sealed record Response(
        Guid Id,
        string Nombre,
        string? Descripcion,
        bool EsSistema,
        DateTime FechaCreacionUtc);

    public sealed class Validator : AbstractValidator<Command>
    {
        public Validator()
        {
            RuleFor(x => x.Id)
                .NotEmpty().WithMessage("El identificador del rol es obligatorio.");

            RuleFor(x => x.Nombre)
                .NotEmpty().WithMessage("El nombre del rol es obligatorio.")
                .MaximumLength(50).WithMessage("El nombre del rol no puede superar los 50 caracteres.");

            RuleFor(x => x.Descripcion)
                .MaximumLength(200).WithMessage("La descripción no puede superar los 200 caracteres.");
        }
    }

    public sealed class Handler(AppDbContext dbContext) : IRequestHandler<Command, Result<Response>>
    {
        public async Task<Result<Response>> Handle(Command request, CancellationToken cancellationToken)
        {
            var rol = await dbContext.Roles
                .FirstOrDefaultAsync(r => r.Id == request.Id, cancellationToken);

            if (rol is null)
            {
                return Error.NotFound(
                    "Roles.NoEncontrado",
                    $"No se encontró el rol con Id '{request.Id}'.");
            }

            var nuevoNombre = request.Nombre.Trim();

            if (rol.EsSistema && !string.Equals(rol.Nombre, nuevoNombre, StringComparison.OrdinalIgnoreCase))
            {
                return Error.Conflict(
                    "Roles.RolSistemaNoRenombrable",
                    $"No se puede cambiar el nombre del rol del sistema '{rol.Nombre}'.");
            }

            var nombreNormalizado = nuevoNombre.ToLowerInvariant();
            var nombreDuplicado = await dbContext.Roles
                .AnyAsync(r => r.Id != rol.Id && r.Nombre.ToLower() == nombreNormalizado, cancellationToken);

            if (nombreDuplicado)
            {
                return Error.Conflict(
                    "Roles.NombreDuplicado",
                    $"Ya existe otro rol con el nombre '{nuevoNombre}'.");
            }

            rol.Actualizar(nuevoNombre, request.Descripcion);
            await dbContext.SaveChangesAsync(cancellationToken);

            return new Response(
                rol.Id,
                rol.Nombre,
                rol.Descripcion,
                rol.EsSistema,
                rol.FechaCreacionUtc);
        }
    }

    public sealed class Endpoint : IEndpoint
    {
        public void MapEndpoint(IEndpointRouteBuilder app)
        {
            app.MapPut("/api/roles/{id:guid}", async (
                Guid id,
                Request request,
                ISender sender,
                CancellationToken cancellationToken) =>
            {
                var command = new Command(id, request.Nombre, request.Descripcion);
                var result = await sender.Send(command, cancellationToken);

                return result.Match(
                    value => Results.Ok(value),
                    failure => failure.ToProblemDetails());
            })
            .RequirePermission(Permissions.Roles.Manage)
            .WithTags("Roles")
            .WithName("ActualizarRol");
        }
    }
}
