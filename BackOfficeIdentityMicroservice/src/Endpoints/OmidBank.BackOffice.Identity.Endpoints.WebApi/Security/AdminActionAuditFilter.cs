using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.SecurityEvents.Abstractions;
using OmidBank.BackOffice.Identity.Core.Domain.SecurityEvents;

namespace OmidBank.BackOffice.Identity.Endpoints.WebApi.Security;

/// <summary>
/// هر کار ادمین مستقیم انجام می‌شود (بدون درخواست تأیید) ولی لاگ می‌خورد: هر درخواست غیر GET به یک Endpoint با
/// <see cref="PanelAuthorizeAttribute"/> یک رویداد <see cref="ESecurityEventType.AdminAction"/> می‌سازد.
/// <list type="bullet">
/// <item>چه کسی: ActorUserId از نشست (خود SecurityEventLog پر می‌کند)، به‌اضافهٔ IP، مرورگر و مسیر.</item>
/// <item>چه کاری: متد و مسیر، شناسهٔ هدف، و ورودی درخواست بدون رمز و توکن (حداکثر ۵۰۰ نویسه).</item>
/// <item>نتیجه: موفق یا ناموفق با کد HTTP؛ تلاش‌های ردشده هم ثبت می‌شوند.</item>
/// </list>
/// 401 و 403 را SecurityEventMiddleware ثبت می‌کند و ورود و خروج را AuthenticationService؛ این‌ها اینجا تکرار نمی‌شوند.
/// خطا در ثبت لاگ هرگز درخواست را خراب نمی‌کند.
/// </summary>
public sealed partial class AdminActionAuditFilter(ISecurityEventLog log, ILogger<AdminActionAuditFilter> logger) : IAsyncActionFilter
{
    private const string Masked = "***";

    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        var http = context.HttpContext;
        if (HttpMethods.IsGet(http.Request.Method) || HttpMethods.IsHead(http.Request.Method) ||
            !context.ActionDescriptor.FilterDescriptors.Any(f => f.Filter is PanelAuthorizeAttribute))
        {
            await next();
            return;
        }

        var input = Describe(context.ActionArguments);
        var executed = await next();

        var status = executed.Exception is not null && !executed.ExceptionHandled
            ? StatusCodes.Status500InternalServerError
            : StatusOf(executed.Result) ?? http.Response.StatusCode;
        var success = status is >= 200 and < 300;
        var target = context.RouteData.Values.TryGetValue("id", out var id) && Guid.TryParse(id?.ToString(), out var guid)
            ? guid
            : (Guid?)null;
        var isUser = string.Equals(context.RouteData.Values["controller"]?.ToString(), "PanelUsers", StringComparison.OrdinalIgnoreCase);

        try
        {
            await log.WriteNowAsync(ESecurityEventType.AdminAction, success, isUser ? target : null, null,
                $"{http.Request.Method} {context.ActionDescriptor.AttributeRouteInfo?.Template} → {status}" +
                (target is null || isUser ? "" : $" id={target}") + (input is null ? "" : $" {input}"),
                CancellationToken.None);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Admin action audit could not be written");
        }
    }

    /// <summary>ورودی Action به JSON، بدون هر فیلدی که نامش رمز، توکن، کد یا secret است.</summary>
    internal static string? Describe(IDictionary<string, object?> arguments)
    {
        var values = arguments.Where(a => a.Value is not null and not CancellationToken).ToList();
        if (values.Count == 0)
            return null;

        var json = JToken.FromObject(values.Count == 1 ? values[0].Value! : values.ToDictionary(a => a.Key, a => a.Value));
        Mask(json);
        return json.ToString(Formatting.None);
    }

    private static void Mask(JToken token)
    {
        if (token is not JContainer container)
            return;

        foreach (var property in container.Descendants().OfType<JProperty>().ToList())
            if (SensitiveName().IsMatch(property.Name))
                property.Value = Masked;
    }

    private static int? StatusOf(IActionResult? result) => result switch
    {
        IStatusCodeActionResult { StatusCode: { } code } => code,
        ObjectResult => StatusCodes.Status200OK,
        _ => null
    };

    [GeneratedRegex("password|token|secret|captcha|otp|^code$", RegexOptions.IgnoreCase)]
    private static partial Regex SensitiveName();
}
