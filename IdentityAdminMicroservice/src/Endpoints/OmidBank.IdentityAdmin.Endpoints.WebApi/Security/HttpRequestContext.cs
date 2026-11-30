using Microsoft.AspNetCore.Http;
using OmidBank.IdentityAdmin.Core.Contracts.Services.Common.Abstractions;
using OmidBank.IdentityAdmin.Core.Contracts.Services.PanelAccess.Response;

namespace OmidBank.IdentityAdmin.Endpoints.WebApi.Security;

/// <summary>
/// <see cref="IRequestContext"/> over the current HTTP request. The client IP is the connection's; behind the gateway
/// the Host's forwarded-headers middleware puts the real one there.
/// </summary>
public sealed class HttpRequestContext(IHttpContextAccessor accessor) : IRequestContext
{
    public const string ClientUserAgentHeader = "X-Client-User-Agent";
    internal const string AccessItemKey = "IdentityAdmin.PanelAccess";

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

    public string? AccessToken
    {
        get
        {
            if (Http is null)
                return null;

            var header = Http.Request.Headers.Authorization.ToString();
            if (header.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
                return header["Bearer ".Length..].Trim();

            return Http.Request.Cookies.TryGetValue(PanelTokenCookie.Name, out var cookie) ? cookie : null;
        }
    }

    public Guid? CurrentUserId => (Http?.Items[AccessItemKey] as PanelAccessResponse)?.UserId;
}
