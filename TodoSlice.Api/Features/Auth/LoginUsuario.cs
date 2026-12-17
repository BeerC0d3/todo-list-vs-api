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

public static class LoginUsuario
{
    public sealed record Command(string Email, string Password) : IRequest<Result<AuthResponse>>;

    public sealed class Validator : AbstractValidator<Command>
    {
        public Validator()
        {
            RuleFor(x => x.Email)
                .NotEmpty().WithMessage("El correo electrónico es obligatorio.")
                .EmailAddress().WithMessage("El formato del correo electrónico no es válido.");

            RuleFor(x => x.Password)
                .NotEmpty().WithMessage("La contraseña es obligatoria.");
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
            var normalizedEmail = request.Email.Trim().ToLowerInvariant();

            var usuario = await dbContext.Usuarios
                .Include(u => u.Rol)
                    .ThenInclude(r => r.RolPermisos)
                        .ThenInclude(rp => rp.Permiso)
                .FirstOrDefaultAsync(u => u.Email == normalizedEmail, cancellationToken);

            if (usuario is null || !BCrypt.Net.BCrypt.Verify(request.Password, usuario.PasswordHash))
            {
                return Error.Unauthorized(
                    "Auth.CredencialesInvalidas",
                    "El correo electrónico o la contraseña son incorrectos.");
            }

            if (!usuario.Activo)
            {
                return Error.Forbidden(
                    "Auth.UsuarioInactivo",
                    "La cuenta de usuario se encuentra desactivada.");
            }

            var plainRefreshToken = RefreshTokenHelper.GeneratePlainToken();
            var refreshTokenHash = RefreshTokenHelper.ComputeSha256Hash(plainRefreshToken);
            var nowUtc = DateTime.UtcNow;
            var refreshTokenExpiraEnUtc = nowUtc.AddDays(_jwtOptions.RefreshTokenExpirationDays);
            var accessTokenExpiraEnUtc = nowUtc.AddMinutes(_jwtOptions.AccessTokenExpirationMinutes);

            var refreshToken = new RefreshToken(refreshTokenHash, usuario.Id, refreshTokenExpiraEnUtc);
            dbContext.RefreshTokens.Add(refreshToken);
            await dbContext.SaveChangesAsync(cancellationToken);

            var permisos = usuario.Rol.RolPermisos.Select(rp => rp.Permiso.Codigo);
            var accessToken = jwtTokenGenerator.GenerateAccessToken(usuario, usuario.Rol.Nombre, permisos);

            return new AuthResponse(
                accessToken,
                plainRefreshToken,
                accessTokenExpiraEnUtc,
                refreshTokenExpiraEnUtc);
        }
    }

    public sealed class Endpoint : IEndpoint
    {
        public void MapEndpoint(IEndpointRouteBuilder app)
        {
            app.MapPost("/api/auth/login", async (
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
            .WithName("LoginUsuario");
        }
    }
}
