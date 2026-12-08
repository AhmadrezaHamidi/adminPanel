using Microsoft.AspNetCore.Http;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.Common.Abstractions;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.PanelAccess.Response;

namespace OmidBank.BackOffice.Identity.Endpoints.WebApi.Security;

/// <summary>
/// <see cref="IRequestContext"/> over the current HTTP request. The client IP is the connection's; behind the gateway
/// the Host's forwarded-headers middleware puts the real one there.
/// </summary>
public sealed class HttpRequestContext(IHttpContextAccessor accessor) : IRequestContext
{
    public const string ClientUserAgentHeader = "X-Client-User-Agent";
    internal const string AccessItemKey = "BackOfficeIdentity.PanelAccess";

    private HttpContext? Http => accessor.HttpContext;

    public string? IpAddress => Http?.Connection.RemoteIpAddress?.ToString();

    public string? UserAgent
    {
        get
        {
            var forwarded = Http?.Request.Headers[ClientUserAgentHeader].ToString();
            return string.IsNullOrWhiteSpace(forwarded) ? Http?.Request.Headers.UserAgent.ToString() : forwarded;
        }
    }

    public string? Path => Http?.Request.Path.Value;

    /// <summary>Only the HttpOnly session cookie; an Authorization header is ignored (session-based login).</summary>
    public string? SessionId => Http is null ? null : PanelSessionCookies.ReadSessionId(Http.Request);

    public Guid? CurrentUserId => (Http?.Items[AccessItemKey] as PanelAccessResponse)?.UserId;
}
