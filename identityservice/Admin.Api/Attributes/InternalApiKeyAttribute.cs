using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace Admin.Api.Presentation.Attributes;

/// <summary>
/// فقط سرویس‌های داخلی (Facility): هدر X-Api-Key باید با تنظیم «InternalApi:Key» یکی باشد.
/// اگر کلید تنظیم نشده باشد، Endpoint بسته است (fail-closed).
/// ⚠ اگر پروژه از قبل مکانیزم ApiKeyInternal دارد، همان را جایگزین کن.
/// </summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
public sealed class InternalApiKeyAttribute : Attribute, IAuthorizationFilter
{
    public const string HeaderName = "X-Api-Key";
    public const string ConfigKey = "InternalApi:Key";

    public void OnAuthorization(AuthorizationFilterContext context)
    {
        var expected = context.HttpContext.RequestServices.GetRequiredService<IConfiguration>()[ConfigKey];
        var sent = context.HttpContext.Request.Headers[HeaderName].ToString();

        if (string.IsNullOrEmpty(expected) || string.IsNullOrEmpty(sent) ||
            !CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(expected), Encoding.UTF8.GetBytes(sent)))
            context.Result = new UnauthorizedResult();
    }
}
