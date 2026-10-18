// فقط برای اجرای محلی: فیلتر واقعی پروژه (Admin.Api/Filters) به JwtSettings و IAdminHandlerUtility پکیج نیاز دارد.
// در این میزبان کاری نمی‌کند؛ کنترل دسترسی endpointهای UserManagement با RequirePermission انجام می‌شود.
using Microsoft.AspNetCore.Mvc.Filters;

namespace Admin.Api.Filters;

[AttributeUsage(AttributeTargets.Method | AttributeTargets.Class)]
public sealed class RequirePanelRoleAttribute(params string[] allowedRoles) : ActionFilterAttribute
{
    public IReadOnlyList<string> AllowedRoles { get; } = allowedRoles;
}
