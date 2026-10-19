namespace IdentityService.Domain.Authorization;

/// <summary>نقض قاعدهٔ دامنه‌ای Identity؛ Handler آن را به پاسخ 400 با پیام فارسی تبدیل می‌کند.</summary>
public sealed class IdentityDomainException(string code, string message) : Exception(message)
{
    public string Code { get; } = code;
}

public static class IdentityDomainErrors
{
    public const string InvalidScope = "Identity.InvalidScope";
    public const string ScopeMissing = "Identity.ScopeMissing";
    public const string MixedScopes = "Identity.MixedScopes";
    public const string RoleInactive = "Identity.RoleInactive";
    public const string SystemRoleProtected = "Identity.SystemRoleProtected";
    public const string NotAPermission = "Identity.NotAPermission";
    public const string PermissionInactive = "Identity.PermissionInactive";
    public const string InvalidUserData = "Identity.InvalidUserData";
}
