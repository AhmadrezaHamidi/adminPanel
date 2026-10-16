using Microsoft.AspNetCore.Mvc;

namespace Admin.Api.Presentation.Attributes;

/// <summary>
/// چک مجوز روی Endpoint. کنار [AuthenticationUserAdminByCookie] بگذار.
///
///   [RequirePermission(AdminPermissionKeys.UsersWrite)]
///   [RequirePermission(AdminPermissionKeys.RolesRead, AdminPermissionKeys.GroupsRead)]   ← یکی کافی است
///
/// این Attribute فقط می‌پرسد «کاربر این مجوز را در حداقل یک دامنه دارد؟».
/// اینکه روی «این رکورد خاص» هم مجاز است یا نه، در Handler با ICurrentPanelUser.Value.Permissions.Can(key, resource) چک می‌شود.
/// </summary>
[AttributeUsage(AttributeTargets.Method | AttributeTargets.Class, AllowMultiple = true, Inherited = true)]
public sealed class RequirePermissionAttribute : TypeFilterAttribute
{
    public RequirePermissionAttribute(params string[] anyOfKeys) : base(typeof(PermissionAuthorizationFilter))
    {
        if (anyOfKeys is null || anyOfKeys.Length == 0)
            throw new ArgumentException("حداقل یک کلید مجوز لازم است؛ برای «فقط لاگین» از [RequirePanelSession] استفاده کن.", nameof(anyOfKeys));

        Arguments = [anyOfKeys];
        Order = 100;
    }
}

/// <summary>
/// فقط نشست معتبر لازم است (بدون کلید مجوز)؛ کاربر جاری را برای Handler بارگذاری می‌کند.
/// برای Me و ChangePassword.
/// </summary>
[AttributeUsage(AttributeTargets.Method | AttributeTargets.Class, Inherited = true)]
public sealed class RequirePanelSessionAttribute : TypeFilterAttribute
{
    public RequirePanelSessionAttribute() : base(typeof(PermissionAuthorizationFilter))
    {
        Arguments = [Array.Empty<string>()];
        Order = 100;
    }
}
