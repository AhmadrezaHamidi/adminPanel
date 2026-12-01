using Microsoft.AspNetCore.Http;

namespace OmidBank.AdminPanel.Client;

/// <summary>توکن را مثل AdminPanel می‌خواند: اول Bearer، بعد کوکی HttpOnly.</summary>
internal static class IncomingToken
{
    /// <summary>هدری که AdminPanel برای بررسی دستگاه (SESS-07) می‌خواند.</summary>
    public const string ClientUserAgentHeader = "X-Client-User-Agent";

    public const string CorrelationHeader = "X-Correlation-ID";

    public static string? Read(HttpRequest request, string cookieName)
    {
        var header = request.Headers.Authorization.ToString();
        if (header.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
        {
            var token = header["Bearer ".Length..].Trim();
            return token.Length == 0 ? null : token;
        }

        return request.Cookies.TryGetValue(cookieName, out var cookie) && !string.IsNullOrWhiteSpace(cookie) ? cookie : null;
    }

    /// <summary>
    /// User-Agent مرورگر. اگر این سرویس خودش از سرویس دیگری صدا شده، همان X-Client-User-Agent را جلو می‌بریم تا
    /// AdminPanel مرورگر اصلی را ببیند، نه HttpClient سرویس وسط را.
    /// </summary>
    public static string ClientUserAgent(HttpRequest request)
    {
        var forwarded = request.Headers[ClientUserAgentHeader].ToString();
        return string.IsNullOrWhiteSpace(forwarded) ? request.Headers.UserAgent.ToString() : forwarded;
    }
}
