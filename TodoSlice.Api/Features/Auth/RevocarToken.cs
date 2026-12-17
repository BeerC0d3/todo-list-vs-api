using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using TodoSlice.Api.Common.Auth;
using TodoSlice.Api.Common.Endpoints;
using TodoSlice.Api.Common.Results;
using TodoSlice.Api.Features.Auth.Shared;
using TodoSlice.Api.Infrastructure;

namespace TodoSlice.Api.Features.Auth;

public static class RevocarToken
{
    public sealed record Command(string RefreshToken) : IRequest<Result>;

    public sealed class Validator : AbstractValidator<Command>
    {
        public Validator()
        {
            RuleFor(x => x.RefreshToken)
                .NotEmpty().WithMessage("El refresh token es obligatorio.");
        }
    }

    public sealed class Handler(
        AppDbContext dbContext,
        ICurrentUser currentUser)
        : IRequestHandler<Command, Result>
    {
        public async Task<Result> Handle(Command request, CancellationToken cancellationToken)
        {
            var tokenHash = RefreshTokenHelper.ComputeSha256Hash(request.RefreshToken);

            var storedToken = await dbContext.RefreshTokens
                .FirstOrDefaultAsync(rt => rt.TokenHash == tokenHash, cancellationToken);

            if (storedToken is null)
            {
                return Error.NotFound(
                    "Auth.RefreshTokenNoEncontrado",
                    "El refresh token especificado no existe.");
            }

            if (storedToken.UsuarioId != currentUser.UserId &&
                !currentUser.HasPermission(Permissions.Users.Manage))
            {
                return Error.Forbidden(
                    "Auth.AccesoDenegado",
                    "No tiene permisos para revocar este refresh token.");
            }

            if (storedToken.EstaRevocado)
            {
                return Error.Conflict(
                    "Auth.RefreshTokenYaRevocado",
                    "El refresh token ya se encuentra revocado.");
            }

            storedToken.Revocar();
            await dbContext.SaveChangesAsync(cancellationToken);

            return Result.Success();
        }
    }

    public sealed class Endpoint : IEndpoint
    {
        public void MapEndpoint(IEndpointRouteBuilder app)
        {
            app.MapPost("/api/auth/revoke", async (
                Command command,
                ISender sender,
                CancellationToken cancellationToken) =>
            {
                var result = await sender.Send(command, cancellationToken);

                return result.Match(
                    () => Results.NoContent(),
                    failure => failure.ToProblemDetails());
            })
            .RequireAuthorization()
            .WithTags("Auth")
            .WithName("RevocarToken");
        }
    }
}
