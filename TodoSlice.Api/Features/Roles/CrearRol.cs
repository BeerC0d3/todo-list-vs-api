using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using TodoSlice.Api.Common.Auth;
using TodoSlice.Api.Common.Endpoints;
using TodoSlice.Api.Common.Results;
using TodoSlice.Api.Domain;
using TodoSlice.Api.Infrastructure;

namespace TodoSlice.Api.Features.Roles;

public static class CrearRol
{
    public sealed record Command(string Nombre, string? Descripcion) : IRequest<Result<Response>>;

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
            var nombreNormalizado = request.Nombre.Trim().ToLowerInvariant();

            var exists = await dbContext.Roles
                .AnyAsync(r => r.Nombre.ToLower() == nombreNormalizado, cancellationToken);

            if (exists)
            {
                return Error.Conflict(
                    "Roles.NombreDuplicado",
                    $"Ya existe un rol con el nombre '{request.Nombre.Trim()}'.");
            }

            var rol = new Rol(request.Nombre, request.Descripcion, esSistema: false);

            dbContext.Roles.Add(rol);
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
            app.MapPost("/api/roles", async (
                Command command,
                ISender sender,
                CancellationToken cancellationToken) =>
            {
                var result = await sender.Send(command, cancellationToken);

                return result.Match(
                    value => Results.Created($"/api/roles/{value.Id}", value),
                    failure => failure.ToProblemDetails());
            })
            .RequirePermission(Permissions.Roles.Manage)
            .WithTags("Roles")
            .WithName("CrearRol");
        }
    }
}
