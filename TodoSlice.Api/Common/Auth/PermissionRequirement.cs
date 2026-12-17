using Microsoft.AspNetCore.Authorization;

namespace TodoSlice.Api.Common.Auth;

public sealed class PermissionRequirement(string permission) : IAuthorizationRequirement
{
    public string Permission { get; } = permission;
}
