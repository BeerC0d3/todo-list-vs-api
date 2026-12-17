using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using TodoSlice.Api.Common.Auth;
using TodoSlice.Api.Common.Endpoints;
using TodoSlice.Api.Common.Models;
using TodoSlice.Api.Common.Results;
using TodoSlice.Api.Infrastructure;

namespace TodoSlice.Api.Features.Todos;

public static class ListarTodos
{
    public sealed record Query(
        bool? Completada,
        string? Search,
        int Page = 1,
        int PageSize = 10) : IRequest<Result<PaginatedList<TodoListItemResponse>>>;

    public sealed record TodoListItemResponse(
        Guid Id,
        string Titulo,
        string? Descripcion,
        bool EstaCompletada,
        DateTime FechaCreacionUtc,
        DateTime? FechaActualizacionUtc);

    public sealed class Validator : AbstractValidator<Query>
    {
        public Validator()
        {
            RuleFor(x => x.Page)
                .GreaterThanOrEqualTo(1).WithMessage("El número de página debe ser mayor o igual a 1.");

            RuleFor(x => x.PageSize)
                .InclusiveBetween(1, 100).WithMessage("El tamaño de página debe estar entre 1 y 100.");

            RuleFor(x => x.Search)
                .MaximumLength(100).WithMessage("El texto de búsqueda no puede superar los 100 caracteres.");
        }
    }

    public sealed class Handler(AppDbContext dbContext, ICurrentUser currentUser)
        : IRequestHandler<Query, Result<PaginatedList<TodoListItemResponse>>>
    {
        public async Task<Result<PaginatedList<TodoListItemResponse>>> Handle(
            Query request,
            CancellationToken cancellationToken)
        {
            var query = dbContext.TodoItems
                .AsNoTracking()
                .Where(t => t.UsuarioId == currentUser.UserId);

            if (request.Completada.HasValue)
            {
                query = query.Where(t => t.EstaCompletada == request.Completada.Value);
            }

            if (!string.IsNullOrWhiteSpace(request.Search))
            {
                var pattern = $"%{request.Search.Trim()}%";
                query = query.Where(t =>
                    EF.Functions.ILike(t.Titulo, pattern) ||
                    (t.Descripcion != null && EF.Functions.ILike(t.Descripcion, pattern)));
            }

            var projected = query
                .OrderByDescending(t => t.FechaCreacionUtc)
                .Select(t => new TodoListItemResponse(
                    t.Id,
                    t.Titulo,
                    t.Descripcion,
                    t.EstaCompletada,
                    t.FechaCreacionUtc,
                    t.FechaActualizacionUtc));

            return await PaginatedList<TodoListItemResponse>.CreateAsync(
                projected,
                request.Page,
                request.PageSize,
                cancellationToken);
        }
    }

    public sealed class Endpoint : IEndpoint
    {
        public void MapEndpoint(IEndpointRouteBuilder app)
        {
            app.MapGet("/api/todos", async (
                bool? completada,
                string? search,
                int? page,
                int? pageSize,
                ISender sender,
                CancellationToken cancellationToken) =>
            {
                var query = new Query(completada, search, page ?? 1, pageSize ?? 10);
                var result = await sender.Send(query, cancellationToken);

                return result.Match(
                    value => Results.Ok(value),
                    failure => failure.ToProblemDetails());
            })
            .RequirePermission(Permissions.Todos.Read)
            .WithTags("Todos")
            .WithName("ListarTodos");
        }
    }
}
