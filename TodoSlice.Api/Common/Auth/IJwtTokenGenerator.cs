using TodoSlice.Api.Domain;

namespace TodoSlice.Api.Common.Auth;

public interface IJwtTokenGenerator
{
    string GenerateAccessToken(Usuario usuario, string rolNombre, IEnumerable<string> permisos);
}
