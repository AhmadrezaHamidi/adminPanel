namespace IdentityService.Domain.Authorization;

public sealed class IdentityDomainException(string code, string message) : Exception(message)
{
    public string Code { get; } = code;
}

public static class IdentityDomainErrors
{
    public const string InvalidScope = "Identity.InvalidScope";
    public const string ScopeNotAllowedForRole = "Identity.ScopeNotAllowedForRole";
    public const string RoleInactive = "Identity.RoleInactive";
    public const string RoleAlreadyAssigned = "Identity.RoleAlreadyAssigned";
    public const string SystemRoleProtected = "Identity.SystemRoleProtected";
    public const string PermissionInactive = "Identity.PermissionInactive";
    public const string UserInactive = "Identity.UserInactive";
    public const string InvalidUserData = "Identity.InvalidUserData";
}
