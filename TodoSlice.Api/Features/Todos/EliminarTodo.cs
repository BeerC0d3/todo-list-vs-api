using MediatR;
using Microsoft.EntityFrameworkCore;
using TodoSlice.Api.Common.Auth;
using TodoSlice.Api.Common.Endpoints;
using TodoSlice.Api.Common.Results;
using TodoSlice.Api.Infrastructure;

namespace TodoSlice.Api.Features.Todos;

public static class EliminarTodo
{
    public sealed record Command(Guid Id) : IRequest<Result>;

    public sealed class Handler(AppDbContext dbContext, ICurrentUser currentUser)
        : IRequestHandler<Command, Result>
    {
        public async Task<Result> Handle(Command request, CancellationToken cancellationToken)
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

            dbContext.TodoItems.Remove(todo);
            await dbContext.SaveChangesAsync(cancellationToken);

            return Result.Success();
        }
    }

    public sealed class Endpoint : IEndpoint
    {
        public void MapEndpoint(IEndpointRouteBuilder app)
        {
            app.MapDelete("/api/todos/{id:guid}", async (
                Guid id,
                ISender sender,
                CancellationToken cancellationToken) =>
            {
                var result = await sender.Send(new Command(id), cancellationToken);

                return result.Match(
                    () => Results.NoContent(),
                    failure => failure.ToProblemDetails());
            })
            .RequirePermission(Permissions.Todos.Delete)
            .WithTags("Todos")
            .WithName("EliminarTodo");
        }
    }
}
