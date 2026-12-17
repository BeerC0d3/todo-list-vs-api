using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using TodoSlice.Api.Common.Auth;
using TodoSlice.Api.Common.Endpoints;
using TodoSlice.Api.Common.Results;
using TodoSlice.Api.Domain;
using TodoSlice.Api.Features.Auth.Shared;
using TodoSlice.Api.Infrastructure;

namespace TodoSlice.Api.Features.Auth;

public static class RefrescarToken
{
    public sealed record Command(string RefreshToken) : IRequest<Result<AuthResponse>>;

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
        IJwtTokenGenerator jwtTokenGenerator,
        IOptions<JwtOptions> jwtOptions)
        : IRequestHandler<Command, Result<AuthResponse>>
    {
        private readonly JwtOptions _jwtOptions = jwtOptions.Value;

        public async Task<Result<AuthResponse>> Handle(Command request, CancellationToken cancellationToken)
        {
            var tokenHash = RefreshTokenHelper.ComputeSha256Hash(request.RefreshToken);

            var storedToken = await dbContext.RefreshTokens
                .Include(rt => rt.Usuario)
                    .ThenInclude(u => u.Rol)
                        .ThenInclude(r => r.RolPermisos)
                            .ThenInclude(rp => rp.Permiso)
                .FirstOrDefaultAsync(rt => rt.TokenHash == tokenHash, cancellationToken);

            if (storedToken is null)
            {
                return Error.Unauthorized(
                    "Auth.RefreshTokenInvalido",
                    "El refresh token proporcionado no es válido.");
            }

            if (storedToken.EstaRevocado)
            {
                return Error.Unauthorized(
                    "Auth.RefreshTokenRevocado",
                    "El refresh token ya fue revocado.");
            }

            if (!storedToken.EstaActivo)
            {
                return Error.Unauthorized(
                    "Auth.RefreshTokenExpirado",
                    "El refresh token ha expirado.");
            }

            var usuario = storedToken.Usuario;
            if (!usuario.Activo)
            {
                return Error.Forbidden(
                    "Auth.UsuarioInactivo",
                    "La cuenta de usuario se encuentra desactivada.");
            }

            var newPlainRefreshToken = RefreshTokenHelper.GeneratePlainToken();
            var newRefreshTokenHash = RefreshTokenHelper.ComputeSha256Hash(newPlainRefreshToken);
            var nowUtc = DateTime.UtcNow;
            var refreshTokenExpiraEnUtc = nowUtc.AddDays(_jwtOptions.RefreshTokenExpirationDays);
            var accessTokenExpiraEnUtc = nowUtc.AddMinutes(_jwtOptions.AccessTokenExpirationMinutes);

            storedToken.Revocar(newRefreshTokenHash);

            var newRefreshToken = new RefreshToken(newRefreshTokenHash, usuario.Id, refreshTokenExpiraEnUtc);
            dbContext.RefreshTokens.Add(newRefreshToken);
            await dbContext.SaveChangesAsync(cancellationToken);

            var permisosActuales = usuario.Rol.RolPermisos.Select(rp => rp.Permiso.Codigo);
            var newAccessToken = jwtTokenGenerator.GenerateAccessToken(usuario, usuario.Rol.Nombre, permisosActuales);

            return new AuthResponse(
                newAccessToken,
                newPlainRefreshToken,
                accessTokenExpiraEnUtc,
                refreshTokenExpiraEnUtc);
        }
    }

    public sealed class Endpoint : IEndpoint
    {
        public void MapEndpoint(IEndpointRouteBuilder app)
        {
            app.MapPost("/api/auth/refresh", async (
                Command command,
                ISender sender,
                CancellationToken cancellationToken) =>
            {
                var result = await sender.Send(command, cancellationToken);

                return result.Match(
                    value => Results.Ok(value),
                    failure => failure.ToProblemDetails());
            })
            .AllowAnonymous()
            .WithTags("Auth")
            .WithName("RefrescarToken");
        }
    }
}
