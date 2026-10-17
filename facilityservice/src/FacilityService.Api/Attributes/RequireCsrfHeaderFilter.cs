using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace FacilityService.Api.Attributes;

/// <summary>
/// دفاع CSRF برای کوکی نشست (SameSite=None روی HTTPS): هر درخواست نوشتنی (POST/PUT/PATCH/DELETE) باید هدر
/// <c>X-Panel-Csrf</c> داشته باشد. فرم HTML و fetch بین‌سایتی «ساده» نمی‌توانند هدر سفارشی بفرستند و هدر سفارشی
/// preflight می‌خواهد؛ چون برای Facility هیچ CORS ای باز نشده، مرورگر آن را رد می‌کند.
/// اگر مرورگر <c>Sec-Fetch-Site: cross-site</c> بفرستد، حتی با هدر رد می‌شود (لایهٔ دوم).
/// ⚠ اگر فرانت روی دامنهٔ دیگری است و CORS باز می‌کنی: فقط همان Origin فرانت، با AllowCredentials و فقط همین هدر مجاز شود.
/// Endpointهای داخلی با X-Api-Key (سرویس‌به‌سرویس، بدون کوکی) معاف‌اند.
/// </summary>
public sealed class RequireCsrfHeaderFilter : IAuthorizationFilter
{
    public const string HeaderName = "X-Panel-Csrf";
    public const string HeaderValue = "1";

    public void OnAuthorization(AuthorizationFilterContext context)
    {
        var request = context.HttpContext.Request;
        if (HttpMethods.IsGet(request.Method) || HttpMethods.IsHead(request.Method) || HttpMethods.IsOptions(request.Method))
            return;

        // سرویس‌به‌سرویس: کوکی کاربر در کار نیست ← CSRF معنی ندارد (خود Endpoint کلید API را چک می‌کند)
        if (context.ActionDescriptor.EndpointMetadata.OfType<FacilityInternalApiKeyAttribute>().Any())
            return;

        var crossSite = string.Equals(request.Headers["Sec-Fetch-Site"].ToString(), "cross-site", StringComparison.OrdinalIgnoreCase);
        if (crossSite || request.Headers[HeaderName].ToString() != HeaderValue)
        {
            context.HttpContext.RequestServices.GetRequiredService<ILogger<RequireCsrfHeaderFilter>>()
                .LogWarning("CSRF guard rejected {Method} {Path} (cross-site: {CrossSite})", request.Method, request.Path, crossSite);
            context.Result = new ObjectResult(new { statusCode = 403, message = "درخواست نامعتبر است؛ صفحه را دوباره بارگذاری کنید." })
            {
                StatusCode = StatusCodes.Status403Forbidden,
            };
        }
    }
}
