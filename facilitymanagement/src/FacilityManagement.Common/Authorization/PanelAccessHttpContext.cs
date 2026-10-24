using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;

namespace FacilityManagement.Common.Authorization;

/// <summary>
/// دسترسی کاربر جاری در طول یک درخواست. یک بار از روی توکن بارگذاری می‌شود و در HttpContext.Items می‌ماند،
/// پس چند [RequirePermission] روی یک اکشن یا خواندن دوباره در کنترلر، دوباره Identity/دیتابیس را صدا نمی‌زند.
/// </summary>
public static class PanelAccessHttpContext
{
    private const string ItemKey = "__PanelAccess";

    /// <summary>دسترسی کاربر جاری (بعد از [RequirePermission])؛ null اگر بارگذاری نشده یا توکن نامعتبر است.</summary>
    public static PanelAccess? GetPanelAccess(this HttpContext httpContext) => httpContext.Items[ItemKey] as PanelAccess;

    /// <summary>یک بار در هر درخواست از روی توکن بارگذاری می‌شود. خطای provider (Identity/Redis/DB) بالا می‌رود و ذخیره نمی‌شود.</summary>
    public static async Task<PanelAccess?> LoadAsync(HttpContext httpContext)
    {
        if (httpContext.Items.TryGetValue(ItemKey, out var loaded))
            return loaded as PanelAccess;

        var provider = httpContext.RequestServices.GetRequiredService<IPanelAccessProvider>();
        var token = provider.ReadToken(httpContext);
        var access = string.IsNullOrWhiteSpace(token) ? null : await provider.GetByTokenAsync(token!, httpContext.RequestAborted);
        httpContext.Items[ItemKey] = access;
        return access;
    }
}
