using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using TodoSlice.Api.Common.Auth;
using TodoSlice.Api.Common.Endpoints;
using TodoSlice.Api.Common.Models;
using TodoSlice.Api.Common.Results;
using TodoSlice.Api.Infrastructure;

namespace TodoSlice.Api.Features.Usuarios;

public static class ListarUsuarios
{
    public sealed record Query(
        bool? Activo,
        Guid? RolId,
        string? Search,
        int Page = 1,
        int PageSize = 10) : IRequest<Result<PaginatedList<UsuarioListItemResponse>>>;

    public sealed record UsuarioListItemResponse(
        Guid Id,
        string Nombre,
        string Email,
        bool Activo,
        Guid RolId,
        string RolNombre,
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
        : IRequestHandler<Query, Result<PaginatedList<UsuarioListItemResponse>>>
    {
        public async Task<Result<PaginatedList<UsuarioListItemResponse>>> Handle(
            Query request,
            CancellationToken cancellationToken)
        {
            var query = dbContext.Usuarios.AsNoTracking();

            if (request.Activo.HasValue)
            {
                query = query.Where(u => u.Activo == request.Activo.Value);
            }

            if (request.RolId.HasValue)
            {
                query = query.Where(u => u.RolId == request.RolId.Value);
            }

            if (!string.IsNullOrWhiteSpace(request.Search))
            {
                var pattern = $"%{request.Search.Trim()}%";
                query = query.Where(u =>
                    EF.Functions.ILike(u.Nombre, pattern) ||
                    EF.Functions.ILike(u.Email, pattern));
            }

            var projected = query
                .OrderByDescending(u => u.FechaCreacionUtc)
                .Select(u => new UsuarioListItemResponse(
                    u.Id,
                    u.Nombre,
                    u.Email,
                    u.Activo,
                    u.RolId,
                    u.Rol.Nombre,
                    u.FechaCreacionUtc,
                    u.FechaActualizacionUtc));

            return await PaginatedList<UsuarioListItemResponse>.CreateAsync(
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
            app.MapGet("/api/admin/usuarios", async (
                bool? activo,
                Guid? rolId,
                string? search,
                int? page,
                int? pageSize,
                ISender sender,
                CancellationToken cancellationToken) =>
            {
                var query = new Query(activo, rolId, search, page ?? 1, pageSize ?? 10);
                var result = await sender.Send(query, cancellationToken);

                return result.Match(
                    value => Results.Ok(value),
                    failure => failure.ToProblemDetails());
            })
            .RequirePermission(Permissions.Users.Read)
            .WithTags("Usuarios")
            .WithName("ListarUsuarios");
        }
    }
}
