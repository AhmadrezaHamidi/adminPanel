namespace IdentityService.Domain.Authorization;

/// <summary>
/// کلیدهای مجوز ماژول مدیریت کاربران پنل.
/// کلید منتشرشده هرگز تغییر نام نمی‌دهد و حذف نمی‌شود (فقط غیرفعال).
/// کلیدهای Facility در پکیج مشترک جدا تعریف می‌شوند.
/// </summary>
public static class AdminPermissionKeys
{
    public const string PermissionsRead = "admin.permissions.read";
    public const string PermissionsWrite = "admin.permissions.write";

    public const string RolesRead = "admin.roles.read";
    public const string RolesWrite = "admin.roles.write";

    public const string GroupsRead = "admin.groups.read";
    public const string GroupsWrite = "admin.groups.write";

    public const string UsersRead = "admin.users.read";
    public const string UsersWrite = "admin.users.write";
    public const string UsersAssign = "admin.users.assign";
    public const string UsersResetPassword = "admin.users.reset-password";
    public const string UsersRevokeSessions = "admin.users.revoke-sessions";

    public const string AuditRead = "admin.audit.read";
}
