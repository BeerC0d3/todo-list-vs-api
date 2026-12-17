using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using TodoSlice.Api.Common.Auth;
using TodoSlice.Api.Common.Endpoints;
using TodoSlice.Api.Common.Results;
using TodoSlice.Api.Infrastructure;

namespace TodoSlice.Api.Features.Todos;

public static class ActualizarTodo
{
    public sealed record Request(string Titulo, string? Descripcion);

    public sealed record Command(Guid Id, string Titulo, string? Descripcion) : IRequest<Result<Response>>;

    public sealed record Response(
        Guid Id,
        string Titulo,
        string? Descripcion,
        bool EstaCompletada,
        DateTime FechaCreacionUtc,
        DateTime? FechaActualizacionUtc);

    public sealed class Validator : AbstractValidator<Command>
    {
        public Validator()
        {
            RuleFor(x => x.Id)
                .NotEmpty().WithMessage("El identificador de la tarea es obligatorio.");

            RuleFor(x => x.Titulo)
                .NotEmpty().WithMessage("El título de la tarea es obligatorio.")
                .MaximumLength(150).WithMessage("El título no puede superar los 150 caracteres.");

            RuleFor(x => x.Descripcion)
                .MaximumLength(500).WithMessage("La descripción no puede superar los 500 caracteres.");
        }
    }

    public sealed class Handler(AppDbContext dbContext, ICurrentUser currentUser)
        : IRequestHandler<Command, Result<Response>>
    {
        public async Task<Result<Response>> Handle(Command request, CancellationToken cancellationToken)
        {
            var todo = await dbContext.TodoItems
                .FirstOrDefaultAsync(
                    t => t.Id == request.Id && t.UsuarioId == currentUser.UserId,
                    cancellationToken);

            if (todo is null)
            {
                return Error.NotFound(
                    "Todos.NoEncontrado",
                    $"No se encontró la tarea con Id '{request.Id}'.");
            }

            if (!todo.EstaCompletada)
            {
                var tituloNormalizado = request.Titulo.Trim().ToLowerInvariant();
                var duplicadoPendiente = await dbContext.TodoItems
                    .AnyAsync(
                        t => t.Id != todo.Id &&
                             t.UsuarioId == currentUser.UserId &&
                             !t.EstaCompletada &&
                             t.Titulo.ToLower() == tituloNormalizado,
                        cancellationToken);

                if (duplicadoPendiente)
                {
                    return Error.Conflict(
                        "Todos.TituloDuplicadoPendiente",
                        $"Ya tiene otra tarea pendiente con el título '{request.Titulo.Trim()}'.");
                }
            }

            todo.Actualizar(request.Titulo, request.Descripcion);
            await dbContext.SaveChangesAsync(cancellationToken);

            return new Response(
                todo.Id,
                todo.Titulo,
                todo.Descripcion,
                todo.EstaCompletada,
                todo.FechaCreacionUtc,
                todo.FechaActualizacionUtc);
        }
    }

    public sealed class Endpoint : IEndpoint
    {
        public void MapEndpoint(IEndpointRouteBuilder app)
        {
            app.MapPut("/api/todos/{id:guid}", async (
                Guid id,
                Request request,
                ISender sender,
                CancellationToken cancellationToken) =>
            {
                var command = new Command(id, request.Titulo, request.Descripcion);
                var result = await sender.Send(command, cancellationToken);

                return result.Match(
                    value => Results.Ok(value),
                    failure => failure.ToProblemDetails());
            })
            .RequirePermission(Permissions.Todos.Update)
            .WithTags("Todos")
            .WithName("ActualizarTodo");
        }
    }
}
