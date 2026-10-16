using IdentityService.Application.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using OmidBank.Common.Cookie;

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
    PanelSessionResolver resolver,
    ILogger<PermissionAuthorizationFilter> logger) : IAsyncAuthorizationFilter
{
    public async Task OnAuthorizationAsync(AuthorizationFilterContext context)
    {
        var http = context.HttpContext;

        // ⚠ اگر AuthenticationUserAdminByCookie توکن را از هدر هم می‌خواند، همان منطق را اینجا بگذار.
        var resolution = await resolver.ResolveAsync(http.Request.Cookies[CookieKey.Token], http.RequestAborted);
        if (!resolution.IsValid)
        {
            if (resolution.Failure == PanelSessionFailure.SessionRevoked)
                logger.LogInformation("Session revoked (permission version changed) for {Path}", http.Request.Path);
            context.Result = Unauthorized();
            return;
        }

        var current = resolution.User!;
        if (anyOfKeys.Length > 0 && !anyOfKeys.Any(current.Permissions.HasAnywhere))
        {
            logger.LogWarning("Permission denied. User {UserId} lacks any of [{Keys}] for {Path}",
                current.Id, string.Join(", ", anyOfKeys), http.Request.Path);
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
