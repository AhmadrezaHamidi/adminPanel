#nullable enable
using IdentityService.Application.Services.SecurityEvents;
using IdentityService.Domain.Entity.UserManagement.SecurityEvents;
using OmidBank.Common.Authorization;

namespace Admin.Api.Middlewares;

/// <summary>
/// پنتست WSTG-CONF-12 / LOG-01..05: پاسخ‌های 401 و 403 (AccessDenied) و 429 (IpLocked) را در PanelSecurityEvent ثبت می‌کند.
/// قبل از UseIpRateLimiting قرار می‌گیرد تا 429 آن را هم ببیند، و بعد از UseForwardedHeaders تا IP واقعی کلاینت ثبت شود.
/// 401/403 مسیرهای Authentication/* ثبت نمی‌شود چون LoginHandler خودش LoginFailed را با علت دقیق ثبت می‌کند.
/// </summary>
public sealed class SecurityEventMiddleware
{
    private readonly RequestDelegate _next;

    public SecurityEventMiddleware(RequestDelegate next) => _next = next;

    public async Task InvokeAsync(HttpContext context, ISecurityEventLogger securityEvents)
    {
        await _next(context);

        if (HttpMethods.IsOptions(context.Request.Method))
            return;

        var status = context.Response.StatusCode;
        if (status == StatusCodes.Status429TooManyRequests)
        {
            await securityEvents.LogAsync(PanelSecurityEventType.IpLocked, false, reason: "محدودیت تعداد درخواست (429)");
            return;
        }

        if (status is StatusCodes.Status401Unauthorized or StatusCodes.Status403Forbidden
            && !context.Request.Path.StartsWithSegments("/Authentication", StringComparison.OrdinalIgnoreCase))
        {
            // در 403 کاربر احراز شده و GetPanelAccess پر است؛ در 401 کاربر نامعلوم است
            await securityEvents.LogAsync(PanelSecurityEventType.AccessDenied, false,
                context.GetPanelAccess()?.PanelUserId,
                reason: status == StatusCodes.Status401Unauthorized ? "احراز هویت نشده (401)" : "عدم مجوز (403)");
        }
    }
}
