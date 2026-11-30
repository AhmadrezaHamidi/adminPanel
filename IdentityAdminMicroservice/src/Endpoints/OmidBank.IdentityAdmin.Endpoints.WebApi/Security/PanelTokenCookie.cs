using Microsoft.AspNetCore.Http;

namespace OmidBank.IdentityAdmin.Endpoints.WebApi.Security;

/// <summary>The access token cookie: HttpOnly, Secure, SameSite=Strict (pentest WSTG-SESS-02).</summary>
public static class PanelTokenCookie
{
    public const string Name = "IdentityAdmin.Token";

    public static void Write(HttpResponse response, string token, DateTime expiresAt) =>
        response.Cookies.Append(Name, token, new CookieOptions
        {
            HttpOnly = true,
            Secure = true,
            SameSite = SameSiteMode.Strict,
            Path = "/",
            Expires = new DateTimeOffset(expiresAt)
        });

    public static void Clear(HttpResponse response) =>
        response.Cookies.Delete(Name, new CookieOptions { HttpOnly = true, Secure = true, SameSite = SameSiteMode.Strict, Path = "/" });
}
