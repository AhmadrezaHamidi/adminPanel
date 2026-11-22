using Microsoft.AspNetCore.Http;
using System.Security.Cryptography;
using System.Text;

namespace IdentityService.Application.Handler.Admin;

/// <summary>
/// پنتست WSTG-SESS-07: نشست پنل به دستگاه (هش User-Agent) بسته می‌شود.
/// ورود (LoginHandler) هش را در Redis می‌نویسد و PanelAccessProvider در هر درخواست مقایسه می‌کند؛ نابرابر ← 401.
/// درخواست Resolve از Facility، User-Agent ِ مرورگر را در هدر X-Client-User-Agent می‌فرستد.
/// نشست‌های قبل از این تغییر کلید ندارند و مثل قبل کار می‌کنند.
/// </summary>
public static class PanelSessionDevice
{
    public const string ForwardedUserAgentHeader = "X-Client-User-Agent";

    public static string Key(string token) => $"Admin:SessionDevice:{token}";

    public static string Fingerprint(HttpContext httpContext)
    {
        var userAgent = httpContext.Request.Headers[ForwardedUserAgentHeader].ToString();
        if (string.IsNullOrEmpty(userAgent))
            userAgent = httpContext.Request.Headers.UserAgent.ToString();
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(userAgent)));
    }
}
