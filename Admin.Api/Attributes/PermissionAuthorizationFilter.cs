using IdentityService.Application.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using OmidBank.Common.Cookie;
using OmidBank.Common.JwtHelper;

namespace Admin.Api.Presentation.Attributes;

/// <summary>
/// منطق [RequirePermission] و [RequirePanelSession]:
///   ۱. توکن از کوکی خوانده و اعتبارسنجی می‌شود.
///   ۲. کاربر فعال + مجوزهای مؤثر با آخرین نسخهٔ دسترسی (IPermissionProvider).
///   ۳. اگر نشست قبل از آخرین تغییر دسترسی ساخته شده ← 401 (معیار پذیرش ۶: خروج و ورود دوباره).
///   ۴. اگر کلیدی خواسته شده و کاربر هیچ‌کدام را در هیچ دامنه‌ای ندارد ← 403.
///   ۵. کاربر جاری در HttpContext.Items برای Handler.
/// </summary>
public sealed class PermissionAuthorizationFilter(
    string[] anyOfKeys,
    IJwtService jwtService,
    IPermissionProvider permissionProvider,
    IPanelSessionStore sessions,
    ILogger<PermissionAuthorizationFilter> logger) : IAsyncAuthorizationFilter
{
    public async Task OnAuthorizationAsync(AuthorizationFilterContext context)
    {
        var http = context.HttpContext;

        // ⚠ اگر AuthenticationUserAdminByCookie توکن را از هدر هم می‌خواند، همان منطق را اینجا بگذار.
        var token = http.Request.Cookies[CookieKey.Token];
        if (string.IsNullOrEmpty(token))
        {
            context.Result = Unauthorized();
            return;
        }

        // ⚠ امضای ValidateToken از کد Facility برداشته شده: (bool isValid, _, claims با UserId)
        var validation = jwtService.ValidateToken(token);
        if (!validation.Item1 || !int.TryParse(validation.Item3?.UserId?.ToString(), out var panelUserId))
        {
            context.Result = Unauthorized();
            return;
        }

        var current = await permissionProvider.GetAsync(panelUserId, http.RequestAborted);
        if (current is null) // کاربر وجود ندارد یا غیرفعال است
        {
            context.Result = Unauthorized();
            return;
        }

        // نشستی که نسخه‌اش از نسخهٔ فعلی کاربر قدیمی‌تر است باطل است. نشست ثبت‌نشده (توکن‌های قبل از استقرار) مجاز است.
        var session = sessions.Get(token);
        if (session is not null && (session.PanelUserId != panelUserId || session.PermissionVersion < current.Permissions.PermissionVersion))
        {
            logger.LogInformation("Session revoked for user {UserId}: version {Old} < {Current}",
                panelUserId, session.PermissionVersion, current.Permissions.PermissionVersion);
            context.Result = Unauthorized();
            return;
        }

        if (anyOfKeys.Length > 0 && !anyOfKeys.Any(current.Permissions.HasAnywhere))
        {
            logger.LogWarning("Permission denied. User {UserId} lacks any of [{Keys}] for {Path}",
                panelUserId, string.Join(", ", anyOfKeys), http.Request.Path);
            context.Result = Forbidden();
            return;
        }

        http.Items[CurrentPanelUserAccessor.HttpContextKey] = current;
    }

    // ⚠ قالب پاسخ را با BaseResult / MessageResponse پروژه یکی کن.
    private static ObjectResult Unauthorized() =>
        new(new { statusCode = 401, message = "نشست نامعتبر است؛ دوباره وارد شوید." }) { StatusCode = StatusCodes.Status401Unauthorized };

    private static ObjectResult Forbidden() =>
        new(new { statusCode = 403, message = "به این بخش دسترسی ندارید." }) { StatusCode = StatusCodes.Status403Forbidden };
}
