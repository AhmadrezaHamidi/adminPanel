using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.Extensions.DependencyInjection;

namespace IdentityService.Common.Authorization;

/// <summary>
/// چک دسترسی روی اکشن یا کنترلر: [RequirePermission("admin.users.read")].
/// بدون توکن معتبر ← 401؛ بدون این کلید ← 403 (معیار پذیرش: «حتی با دستکاری URL»).
/// دسترسی کاربر در HttpContext می‌ماند: HttpContext.GetPanelAccess().
/// </summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = true)]
public sealed class RequirePermissionAttribute(string key) : Attribute, IAsyncAuthorizationFilter
{
    public string Key { get; } = key;

    public async Task OnAuthorizationAsync(AuthorizationFilterContext context)
    {
        var access = await PanelAccessHttpContext.LoadAsync(context.HttpContext);
        if (access is null)
            context.Result = Error(StatusCodes.Status401Unauthorized, "توکن نامعتبر است یا نشست منقضی شده.");
        else if (!access.Has(Key))
            context.Result = Error(StatusCodes.Status403Forbidden, "شما به این بخش دسترسی ندارید.");
    }

    private static ObjectResult Error(int status, string message) =>
        new(new { isSuccess = false, statusCode = status, message, data = (object?)null }) { StatusCode = status };
}

public static class PanelAccessHttpContext
{
    private const string ItemKey = "__PanelAccess";

    /// <summary>دسترسی کاربر جاری (بعد از [RequirePermission])؛ null اگر بارگذاری نشده.</summary>
    public static PanelAccess? GetPanelAccess(this HttpContext httpContext) => httpContext.Items[ItemKey] as PanelAccess;

    /// <summary>یک بار در هر درخواست از روی توکن بارگذاری می‌شود.</summary>
    public static async Task<PanelAccess?> LoadAsync(HttpContext httpContext)
    {
        if (httpContext.Items.TryGetValue(ItemKey, out var loaded))
            return loaded as PanelAccess;

        var provider = httpContext.RequestServices.GetRequiredService<IPanelAccessProvider>();
        var token = provider.ReadToken(httpContext);
        var access = string.IsNullOrWhiteSpace(token) ? null : await provider.GetByTokenAsync(token, httpContext.RequestAborted);
        httpContext.Items[ItemKey] = access;
        return access;
    }
}
