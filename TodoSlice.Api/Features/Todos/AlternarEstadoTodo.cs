using MediatR;
using Microsoft.EntityFrameworkCore;
using TodoSlice.Api.Common.Auth;
using TodoSlice.Api.Common.Endpoints;
using TodoSlice.Api.Common.Results;
using TodoSlice.Api.Infrastructure;

namespace TodoSlice.Api.Features.Todos;

public static class AlternarEstadoTodo
{
    public sealed record Command(Guid Id) : IRequest<Result<Response>>;

    public sealed record Response(
        Guid Id,
        bool EstaCompletada,
        DateTime? FechaActualizacionUtc);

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

            todo.AlternarEstado();
            await dbContext.SaveChangesAsync(cancellationToken);

            return new Response(
                todo.Id,
                todo.EstaCompletada,
                todo.FechaActualizacionUtc);
        }
    }

    public sealed class Endpoint : IEndpoint
    {
        public void MapEndpoint(IEndpointRouteBuilder app)
        {
            app.MapPatch("/api/todos/{id:guid}/estado", async (
                Guid id,
                ISender sender,
                CancellationToken cancellationToken) =>
            {
                var result = await sender.Send(new Command(id), cancellationToken);

                return result.Match(
                    value => Results.Ok(value),
                    failure => failure.ToProblemDetails());
            })
            .RequirePermission(Permissions.Todos.Update)
            .WithTags("Todos")
            .WithName("AlternarEstadoTodo");
        }
    }
}
