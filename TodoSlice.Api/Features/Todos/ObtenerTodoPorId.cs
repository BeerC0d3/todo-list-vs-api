using MediatR;
using Microsoft.EntityFrameworkCore;
using TodoSlice.Api.Common.Auth;
using TodoSlice.Api.Common.Endpoints;
using TodoSlice.Api.Common.Results;
using TodoSlice.Api.Infrastructure;

namespace TodoSlice.Api.Features.Todos;

public static class ObtenerTodoPorId
{
    public sealed record Query(Guid Id) : IRequest<Result<Response>>;

    public sealed record Response(
        Guid Id,
        string Titulo,
        string? Descripcion,
        bool EstaCompletada,
        DateTime FechaCreacionUtc,
        DateTime? FechaActualizacionUtc);

    public sealed class Handler(AppDbContext dbContext, ICurrentUser currentUser)
        : IRequestHandler<Query, Result<Response>>
    {
        public async Task<Result<Response>> Handle(Query request, CancellationToken cancellationToken)
        {
            var todo = await dbContext.TodoItems
                .AsNoTracking()
                .Where(t => t.Id == request.Id && t.UsuarioId == currentUser.UserId)
                .Select(t => new Response(
                    t.Id,
                    t.Titulo,
                    t.Descripcion,
                    t.EstaCompletada,
                    t.FechaCreacionUtc,
                    t.FechaActualizacionUtc))
                .FirstOrDefaultAsync(cancellationToken);

            if (todo is null)
            {
                return Error.NotFound(
                    "Todos.NoEncontrado",
                    $"No se encontró la tarea con Id '{request.Id}'.");
            }

            return todo;
        }
    }

    public sealed class Endpoint : IEndpoint
    {
        public void MapEndpoint(IEndpointRouteBuilder app)
        {
            app.MapGet("/api/todos/{id:guid}", async (
                Guid id,
                ISender sender,
                CancellationToken cancellationToken) =>
            {
                var result = await sender.Send(new Query(id), cancellationToken);

                return result.Match(
                    value => Results.Ok(value),
                    failure => failure.ToProblemDetails());
            })
            .RequirePermission(Permissions.Todos.Read)
            .WithTags("Todos")
            .WithName("ObtenerTodoPorId");
        }
    }
}
