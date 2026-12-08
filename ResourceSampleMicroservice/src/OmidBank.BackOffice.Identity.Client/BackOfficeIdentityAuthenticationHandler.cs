using System.Security.Claims;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace OmidBank.BackOffice.Identity.Client;

/// <summary>
/// Authentication scheme «BackOfficeIdentity»:
/// ۱) خواندن شناسهٔ نشست از کوکی HttpOnly، ۲) بررسی شکل آن و CSRF (برای POST/PUT/PATCH/DELETE)، ۳) گرفتن دسترسی از کش
/// یا BackOfficeIdentity، ۴) ساخت ClaimsPrincipal. بدون هدر CSRF درست پاسخ 403 است.
/// اگر BackOfficeIdentity در دسترس نباشد، پاسخ 503 است نه 401، تا Frontend کاربر را بی‌دلیل از سیستم بیرون نیندازد.
/// </summary>
public sealed class BackOfficeIdentityAuthenticationHandler(
    IOptionsMonitor<AuthenticationSchemeOptions> schemeOptions,
    ILoggerFactory loggerFactory,
    UrlEncoder encoder,
    IOptions<BackOfficeIdentityAuthOptions> panelOptions,
    PanelAccessCache accessCache)
    : AuthenticationHandler<AuthenticationSchemeOptions>(schemeOptions, loggerFactory, encoder)
{
    public const string SchemeName = "BackOfficeIdentity";
    private const string UnavailableItem = "BackOfficeIdentity.Unavailable";
    private const string CsrfItem = "BackOfficeIdentity.CsrfRejected";

    protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        var o = panelOptions.Value;
        var sessionId = IncomingSession.Read(Request, o.CookieName);
        if (sessionId is null)
            return AuthenticateResult.NoResult();

        if (!IncomingSession.IsWellFormed(sessionId))
            return AuthenticateResult.Fail("Malformed session id.");

        if (!IncomingSession.CsrfAllows(Request, o.CsrfCookieName, o.CsrfHeaderName))
        {
            Context.Items[CsrfItem] = true;
            return AuthenticateResult.Fail("Missing or wrong CSRF header.");
        }

        CachedAccess cached;
        try
        {
            cached = await accessCache.GetAsync(sessionId, IncomingSession.ClientUserAgent(Request),
                Request.Headers[IncomingSession.CorrelationHeader].ToString(), Context.RequestAborted);
        }
        catch (BackOfficeIdentityUnavailableException ex)
        {
            Logger.LogWarning(ex, "BackOfficeIdentity is unavailable; request answered 503.");
            Context.Items[UnavailableItem] = true;
            return AuthenticateResult.Fail(ex);
        }

        if (cached.Access is not { } access)
            return AuthenticateResult.Fail("Session ended.");

        return AuthenticateResult.Success(new AuthenticationTicket(ToPrincipal(access), SchemeName));
    }

    protected override async Task HandleChallengeAsync(AuthenticationProperties properties)
    {
        if (Context.Items.ContainsKey(UnavailableItem))
        {
            Response.StatusCode = StatusCodes.Status503ServiceUnavailable;
            Response.Headers.RetryAfter = "5";
            await Response.WriteAsJsonAsync(new ProblemDetails
            {
                Status = StatusCodes.Status503ServiceUnavailable,
                Title = "سرویس احراز هویت موقتاً در دسترس نیست."
            }, options: null, contentType: "application/problem+json");
            return;
        }

        Response.StatusCode = Context.Items.ContainsKey(CsrfItem)
            ? StatusCodes.Status403Forbidden
            : StatusCodes.Status401Unauthorized;
    }

    internal static ClaimsPrincipal ToPrincipal(PanelAccess access)
    {
        var claims = new List<Claim>
        {
            new(PanelClaimTypes.UserId, access.UserId.ToString()),
            new(PanelClaimTypes.UserName, access.UserName),
            new(PanelClaimTypes.SessionId, access.SessionId.ToString()),
            new(PanelClaimTypes.ScopeType, access.ScopeType.ToString())
        };
        if (access.ScopeId is not null)
            claims.Add(new Claim(PanelClaimTypes.ScopeId, access.ScopeId));
        if (access.BranchCode is not null)
            claims.Add(new Claim(PanelClaimTypes.BranchCode, access.BranchCode));
        if (access.MustChangePassword)
            claims.Add(new Claim(PanelClaimTypes.MustChangePassword, "true"));
        claims.AddRange(access.Keys.Select(key => new Claim(PanelClaimTypes.Permission, key)));

        return new ClaimsPrincipal(new ClaimsIdentity(claims, SchemeName, PanelClaimTypes.UserName, null));
    }
}
