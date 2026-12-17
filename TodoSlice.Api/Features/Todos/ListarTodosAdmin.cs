using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using TodoSlice.Api.Common.Auth;
using TodoSlice.Api.Common.Endpoints;
using TodoSlice.Api.Common.Models;
using TodoSlice.Api.Common.Results;
using TodoSlice.Api.Infrastructure;

namespace TodoSlice.Api.Features.Todos;

public static class ListarTodosAdmin
{
    public sealed record Query(
        Guid? UsuarioId,
        bool? Completada,
        string? Search,
        int Page = 1,
        int PageSize = 10) : IRequest<Result<PaginatedList<TodoAdminItemResponse>>>;

    public sealed record TodoAdminItemResponse(
        Guid Id,
        string Titulo,
        string? Descripcion,
        bool EstaCompletada,
        Guid UsuarioId,
        string UsuarioNombre,
        string UsuarioEmail,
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

    public sealed class Handler(AppDbContext dbContext)
        : IRequestHandler<Query, Result<PaginatedList<TodoAdminItemResponse>>>
    {
        public async Task<Result<PaginatedList<TodoAdminItemResponse>>> Handle(
            Query request,
            CancellationToken cancellationToken)
        {
            var query = dbContext.TodoItems.AsNoTracking();

            if (request.UsuarioId.HasValue)
            {
                query = query.Where(t => t.UsuarioId == request.UsuarioId.Value);
            }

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
                .Select(t => new TodoAdminItemResponse(
                    t.Id,
                    t.Titulo,
                    t.Descripcion,
                    t.EstaCompletada,
                    t.UsuarioId,
                    t.Usuario.Nombre,
                    t.Usuario.Email,
                    t.FechaCreacionUtc,
                    t.FechaActualizacionUtc));

            return await PaginatedList<TodoAdminItemResponse>.CreateAsync(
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
            app.MapGet("/api/admin/todos", async (
                Guid? usuarioId,
                bool? completada,
                string? search,
                int? page,
                int? pageSize,
                ISender sender,
                CancellationToken cancellationToken) =>
            {
                var query = new Query(usuarioId, completada, search, page ?? 1, pageSize ?? 10);
                var result = await sender.Send(query, cancellationToken);

                return result.Match(
                    value => Results.Ok(value),
                    failure => failure.ToProblemDetails());
            })
            .RequirePermission(Permissions.Todos.ReadAll)
            .WithTags("Todos")
            .WithName("ListarTodosAdmin");
        }
    }
}
