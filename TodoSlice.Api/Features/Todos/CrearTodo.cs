using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using TodoSlice.Api.Common.Auth;
using TodoSlice.Api.Common.Endpoints;
using TodoSlice.Api.Common.Results;
using TodoSlice.Api.Domain;
using TodoSlice.Api.Infrastructure;

namespace TodoSlice.Api.Features.Todos;

public static class CrearTodo
{
    public sealed record Command(string Titulo, string? Descripcion) : IRequest<Result<Response>>;

    public sealed record Response(
        Guid Id,
        string Titulo,
        string? Descripcion,
        bool EstaCompletada,
        DateTime FechaCreacionUtc);

    public sealed class Validator : AbstractValidator<Command>
    {
        public Validator()
        {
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
            var tituloNormalizado = request.Titulo.Trim().ToLowerInvariant();

            var duplicadoPendiente = await dbContext.TodoItems
                .AnyAsync(
                    t => t.UsuarioId == currentUser.UserId &&
                         !t.EstaCompletada &&
                         t.Titulo.ToLower() == tituloNormalizado,
                    cancellationToken);

            if (duplicadoPendiente)
            {
                return Error.Conflict(
                    "Todos.TituloDuplicadoPendiente",
                    $"Ya tiene una tarea pendiente con el título '{request.Titulo.Trim()}'.");
            }

            var todo = new TodoItem(request.Titulo, request.Descripcion, currentUser.UserId);

            dbContext.TodoItems.Add(todo);
            await dbContext.SaveChangesAsync(cancellationToken);

            return new Response(
                todo.Id,
                todo.Titulo,
                todo.Descripcion,
                todo.EstaCompletada,
                todo.FechaCreacionUtc);
        }
    }

    public sealed class Endpoint : IEndpoint
    {
        public void MapEndpoint(IEndpointRouteBuilder app)
        {
            app.MapPost("/api/todos", async (
                Command command,
                ISender sender,
                CancellationToken cancellationToken) =>
            {
                var result = await sender.Send(command, cancellationToken);

                return result.Match(
                    value => Results.Created($"/api/todos/{value.Id}", value),
                    failure => failure.ToProblemDetails());
            })
            .RequirePermission(Permissions.Todos.Create)
            .WithTags("Todos")
            .WithName("CrearTodo");
        }
    }
}
