namespace IdentityService.Domain.Entity;

/// <summary>
/// [جدید] لاگ امنیتی پنل (ورود، کاربر، نقش، مجوز، نشست). فقط اضافه می‌شود؛ ویرایش و حذف ندارد.
/// رمز، هش رمز، توکن و کپچا هرگز در Before/After ثبت نمی‌شوند.
/// </summary>
public partial class PanelSecurityAuditLogEntity
{
    public long Id { get; private set; }

    /// <summary>یکتا؛ برای کنترل تکرار وقتی رویداد به Facility ارسال می‌شود.</summary>
    public Guid EventId { get; private set; }

    public string Action { get; private set; } = null!;

    public int? ActorPanelUserId { get; private set; }

    public string TargetType { get; private set; } = null!;

    public string? TargetId { get; private set; }

    public string? BeforeJson { get; private set; }

    public string? AfterJson { get; private set; }

    public string? Ip { get; private set; }

    public string? UserAgent { get; private set; }

    public DateTime CreatedAt { get; private set; }

    public static PanelSecurityAuditLogEntity Create(string action, int? actorId, string targetType, string? targetId,
        string? beforeJson, string? afterJson, string? ip, string? userAgent, DateTime now) => new()
    {
        EventId = Guid.NewGuid(),
        Action = action,
        ActorPanelUserId = actorId,
        TargetType = targetType,
        TargetId = targetId,
        BeforeJson = beforeJson,
        AfterJson = afterJson,
        Ip = ip,
        UserAgent = userAgent,
        CreatedAt = now,
    };
}

public static class SecurityAuditActions
{
    public const string LoginSucceeded = "Login.Succeeded";
    public const string LoginFailed = "Login.Failed";
    public const string LoginLocked = "Login.Locked";
    public const string Logout = "Logout";

    public const string UserCreated = "User.Created";
    public const string UserUpdated = "User.Updated";
    public const string UserActivated = "User.Activated";
    public const string UserDeactivated = "User.Deactivated";
    public const string UserPasswordReset = "User.PasswordReset";
    public const string UserPasswordChanged = "User.PasswordChanged";
    public const string UserRolesChanged = "User.RolesChanged";
    public const string UserOverridesChanged = "User.OverridesChanged";
    public const string UserSessionsRevoked = "User.SessionsRevoked";

    public const string RoleCreated = "Role.Created";
    public const string RoleUpdated = "Role.Updated";
    public const string RolePermissionsChanged = "Role.PermissionsChanged";
    public const string RoleActivated = "Role.Activated";
    public const string RoleDeactivated = "Role.Deactivated";

    public const string PermissionUpdated = "Permission.Updated";
    public const string PermissionDeactivated = "Permission.Deactivated";
}
