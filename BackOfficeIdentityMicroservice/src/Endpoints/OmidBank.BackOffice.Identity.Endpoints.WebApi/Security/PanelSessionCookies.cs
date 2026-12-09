using System.Buffers.Text;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Http;

namespace OmidBank.BackOffice.Identity.Endpoints.WebApi.Security;

/// <summary>
/// Session-based login (no token for the frontend). Two cookies, both Secure, SameSite=Strict, Path=/ and with the
/// <c>__Host-</c> prefix (no Domain: a sub-domain cannot set or overwrite them):
/// <list type="bullet">
/// <item><see cref="SessionName"/>: the session id, HttpOnly, so JavaScript never sees it (pentest WSTG-SESS-02).</item>
/// <item><see cref="CsrfName"/>: random, readable by the frontend, which sends it back in <see cref="CsrfHeader"/> on
/// every POST/PUT/PATCH/DELETE (double submit, WSTG-SESS-05). Another site can neither read it nor set the header.</item>
/// </list>
/// Both are browser-session cookies (no Expires/Max-Age): closing the browser drops them. How long a session lasts is
/// decided on the server only (PanelSession.ExpiresAt from Login:SessionLifetimeHours, and Login:IdleTimeoutMinutes).
/// The same names are used by OmidBank.BackOffice.Identity.Client in the other services.
/// </summary>
public static class PanelSessionCookies
{
    // Names kept from before the rename to BackOffice.Identity: changing them would log every user out.
    public const string SessionName = "__Host-AdminPanel.Sid";
    public const string CsrfName = "__Host-AdminPanel.Csrf";
    public const string CsrfHeader = "X-CSRF-Token";

    public static void Write(HttpResponse response, string sessionId)
    {
        response.Cookies.Append(SessionName, sessionId, Options(httpOnly: true));
        response.Cookies.Append(CsrfName, Base64Url.EncodeToString(RandomNumberGenerator.GetBytes(32)), Options(httpOnly: false));
    }

    public static void Clear(HttpResponse response)
    {
        response.Cookies.Delete(SessionName, Options(httpOnly: true));
        response.Cookies.Delete(CsrfName, Options(httpOnly: false));
    }

    public static string? ReadSessionId(HttpRequest request) =>
        request.Cookies.TryGetValue(SessionName, out var value) && !string.IsNullOrWhiteSpace(value) ? value : null;

    /// <summary>GET/HEAD/OPTIONS need nothing; any other method needs the header equal to the CSRF cookie.</summary>
    public static bool CsrfAllows(HttpRequest request)
    {
        if (HttpMethods.IsGet(request.Method) || HttpMethods.IsHead(request.Method) || HttpMethods.IsOptions(request.Method))
            return true;

        var header = request.Headers[CsrfHeader].ToString();
        if (string.IsNullOrEmpty(header) || !request.Cookies.TryGetValue(CsrfName, out var cookie) || string.IsNullOrEmpty(cookie))
            return false;

        return CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(header), Encoding.UTF8.GetBytes(cookie));
    }

    private static CookieOptions Options(bool httpOnly) => new()
    {
        HttpOnly = httpOnly,
        Secure = true,
        SameSite = SameSiteMode.Strict,
        Path = "/",
        IsEssential = true
    };
}
