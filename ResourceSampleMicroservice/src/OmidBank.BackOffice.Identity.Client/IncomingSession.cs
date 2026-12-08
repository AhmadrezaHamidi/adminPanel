using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Http;

namespace OmidBank.BackOffice.Identity.Client;

/// <summary>
/// نشست را مثل BackOfficeIdentity می‌خواند: فقط از کوکی HttpOnly (ورود Session-based؛ هدر Authorization نادیده گرفته می‌شود).
/// </summary>
internal static class IncomingSession
{
    /// <summary>هدری که BackOfficeIdentity برای بررسی دستگاه (SESS-07) می‌خواند.</summary>
    public const string ClientUserAgentHeader = "X-Client-User-Agent";

    public const string CorrelationHeader = "X-Correlation-ID";

    /// <summary>طول شناسهٔ نشست BackOfficeIdentity: ۳۲ بایت تصادفی به Base64Url.</summary>
    public const int SessionIdLength = 43;

    public static string? Read(HttpRequest request, string cookieName) =>
        request.Cookies.TryGetValue(cookieName, out var cookie) && !string.IsNullOrWhiteSpace(cookie) ? cookie : null;

    /// <summary>
    /// فقط شکل شناسه (طول و حروف)، بدون شبکه: مقدار ساختگی هرگز به Redis و BackOfficeIdentity نمی‌رسد، پس کسی نمی‌تواند با
    /// مقدارهای جعلی کش را پر کند یا BackOfficeIdentity را زیر بار ببرد.
    /// </summary>
    public static bool IsWellFormed(string sessionId) =>
        sessionId.Length == SessionIdLength && sessionId.All(c => char.IsAsciiLetterOrDigit(c) || c is '-' or '_');

    /// <summary>
    /// CSRF (double submit): GET/HEAD/OPTIONS آزاد؛ بقیه باید هدر <paramref name="headerName"/> برابر کوکی
    /// <paramref name="cookieName"/> داشته باشند. همان قاعدهٔ PanelSessionCookies.CsrfAllows در BackOfficeIdentity.
    /// </summary>
    public static bool CsrfAllows(HttpRequest request, string cookieName, string headerName)
    {
        if (HttpMethods.IsGet(request.Method) || HttpMethods.IsHead(request.Method) || HttpMethods.IsOptions(request.Method))
            return true;

        var header = request.Headers[headerName].ToString();
        if (string.IsNullOrEmpty(header) || !request.Cookies.TryGetValue(cookieName, out var cookie) || string.IsNullOrEmpty(cookie))
            return false;

        return CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(header), Encoding.UTF8.GetBytes(cookie));
    }

    /// <summary>
    /// User-Agent مرورگر. اگر این سرویس خودش از سرویس دیگری صدا شده، همان X-Client-User-Agent را جلو می‌بریم تا
    /// BackOfficeIdentity مرورگر اصلی را ببیند، نه HttpClient سرویس وسط را.
    /// </summary>
    public static string ClientUserAgent(HttpRequest request)
    {
        var forwarded = request.Headers[ClientUserAgentHeader].ToString();
        return string.IsNullOrWhiteSpace(forwarded) ? request.Headers.UserAgent.ToString() : forwarded;
    }
}
