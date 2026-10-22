using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using OmidBank.Common.Base.Shared;
using static OmidBank.Common.Enums;

namespace FacilityManagement.Common.Authorization;

/// <summary>
/// چک دسترسی پنل، مشترک Identity و Facility:
///   [RequirePermission("admin.users.read")]                     همین کلید لازم است
///   [RequirePermission(K.ApproveKey, K.RejectKey)]              یکی از این کلیدها کافی است
///   [RequirePermission]                                         فقط نشست معتبر
///   چند [RequirePermission] روی یک اکشن/کنترلر                   همه باید برقرار باشند
/// پاسخ‌ها (بدنه: isSuccess، statusCode، message، data):
///   401 توکن نیست یا نامعتبر است · 403 کلید ندارد · 503 سرویس دسترسی (Identity/Redis) در دسترس نیست (fail-closed).
/// دسترسی کاربر بعد از این فیلتر: HttpContext.GetPanelAccess().
/// </summary>
[System.AttributeUsage(System.AttributeTargets.Class | System.AttributeTargets.Method, AllowMultiple = true)]
public sealed class RequirePermissionAttribute : System.Attribute, IAsyncAuthorizationFilter
{
    public const string UnauthorizedMessage = "نشست نامعتبر است؛ دوباره وارد شوید.";
    public const string ForbiddenMessage = "به این بخش دسترسی ندارید.";
    public const string UnavailableMessage = "سرویس احراز هویت در دسترس نیست؛ چند لحظه بعد دوباره تلاش کنید.";

    public RequirePermissionAttribute(params string[] anyOfKeys)
    {
        AnyOfKeys = anyOfKeys;
    }

    /// <summary>داشتن یکی از این کلیدها کافی است؛ خالی یعنی فقط نشست معتبر.</summary>
    public IReadOnlyList<string> AnyOfKeys { get; }

    public async Task OnAuthorizationAsync(AuthorizationFilterContext context)
    {
        var http = context.HttpContext;
        PanelAccess? access;
        try
        {
            access = await PanelAccessHttpContext.LoadAsync(http);
        }
        catch (System.Exception ex) when ((ex is HttpRequestException || ex is TaskCanceledException) && !http.RequestAborted.IsCancellationRequested)
        {
            Logger(http).LogError(ex, "Panel access service is unreachable for {Path}", http.Request.Path);
            context.Result = Error(StatusCodes.Status503ServiceUnavailable, EResponseStatusCode.InternalServerError, UnavailableMessage);
            return;
        }

        if (access is null)
        {
            context.Result = Error(StatusCodes.Status401Unauthorized, EResponseStatusCode.UnAuthorized, UnauthorizedMessage);
            return;
        }

        if (AnyOfKeys.Count > 0 && !AnyOfKeys.Any(access.Has))
        {
            Logger(http).LogWarning("Permission denied. User {UserId} lacks any of [{Keys}] for {Path}",
                access.PanelUserId, string.Join(", ", AnyOfKeys), http.Request.Path);
            context.Result = Error(StatusCodes.Status403Forbidden, EResponseStatusCode.Forbidden, ForbiddenMessage);
        }
    }

    private static ILogger Logger(HttpContext http) =>
        http.RequestServices.GetRequiredService<ILoggerFactory>().CreateLogger(typeof(RequirePermissionAttribute));

    /// <summary>قالب BaseMessageResponse ِ بانک؛ کد HTTP جدا (فرانت با کد HTTP تصمیم می‌گیرد).</summary>
    private static ObjectResult Error(int httpStatus, EResponseStatusCode code, string message)
    {
        var body = MessageResponse.GenerateMessageResponse<object?>(code, null);
        body.Message = message;
        return new ObjectResult(body) { StatusCode = httpStatus };
    }
}
