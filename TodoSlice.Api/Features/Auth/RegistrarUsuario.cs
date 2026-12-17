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

public static class RegistrarUsuario
{
    public sealed record Command(string Nombre, string Email, string Password) : IRequest<Result<AuthResponse>>;

    public sealed class Validator : AbstractValidator<Command>
    {
        public Validator()
        {
            RuleFor(x => x.Nombre)
                .NotEmpty().WithMessage("El nombre es obligatorio.")
                .MaximumLength(100).WithMessage("El nombre no puede superar los 100 caracteres.");

            RuleFor(x => x.Email)
                .NotEmpty().WithMessage("El correo electrónico es obligatorio.")
                .EmailAddress().WithMessage("El formato del correo electrónico no es válido.")
                .MaximumLength(256).WithMessage("El correo electrónico no puede superar los 256 caracteres.");

            RuleFor(x => x.Password)
                .NotEmpty().WithMessage("La contraseña es obligatoria.")
                .MinimumLength(8).WithMessage("La contraseña debe tener al menos 8 caracteres.")
                .MaximumLength(100).WithMessage("La contraseña no puede superar los 100 caracteres.");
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

            var emailExists = await dbContext.Usuarios
                .AnyAsync(u => u.Email == normalizedEmail, cancellationToken);

            if (emailExists)
            {
                return Error.Conflict(
                    "Auth.EmailYaRegistrado",
                    "Ya existe un usuario registrado con este correo electrónico.");
            }

            var userRole = await dbContext.Roles
                .Include(r => r.RolPermisos)
                    .ThenInclude(rp => rp.Permiso)
                .FirstOrDefaultAsync(r => r.Nombre == Common.Auth.Roles.User, cancellationToken);

            if (userRole is null)
            {
                return Error.Failure(
                    "Auth.RolPorDefectoNoEncontrado",
                    $"No se encontró el rol de sistema '{Common.Auth.Roles.User}'. Ejecute el seed inicial.");
            }

            var passwordHash = BCrypt.Net.BCrypt.HashPassword(request.Password);
            var usuario = new Usuario(request.Nombre, normalizedEmail, passwordHash, userRole.Id);

            var plainRefreshToken = RefreshTokenHelper.GeneratePlainToken();
            var refreshTokenHash = RefreshTokenHelper.ComputeSha256Hash(plainRefreshToken);
            var nowUtc = DateTime.UtcNow;
            var refreshTokenExpiraEnUtc = nowUtc.AddDays(_jwtOptions.RefreshTokenExpirationDays);
            var accessTokenExpiraEnUtc = nowUtc.AddMinutes(_jwtOptions.AccessTokenExpirationMinutes);

            var refreshToken = new RefreshToken(refreshTokenHash, usuario.Id, refreshTokenExpiraEnUtc);

            dbContext.Usuarios.Add(usuario);
            dbContext.RefreshTokens.Add(refreshToken);
            await dbContext.SaveChangesAsync(cancellationToken);

            var permisos = userRole.RolPermisos.Select(rp => rp.Permiso.Codigo);
            var accessToken = jwtTokenGenerator.GenerateAccessToken(usuario, userRole.Nombre, permisos);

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
            app.MapPost("/api/auth/register", async (
                Command command,
                ISender sender,
                CancellationToken cancellationToken) =>
            {
                var result = await sender.Send(command, cancellationToken);

                return result.Match(
                    value => Results.Created("/api/auth/register", value),
                    failure => failure.ToProblemDetails());
            })
            .AllowAnonymous()
            .WithTags("Auth")
            .WithName("RegistrarUsuario");
        }
    }
}
