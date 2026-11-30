namespace OmidBank.IdentityAdmin.Core.Contracts.Services.Common.Abstractions;

/// <summary>The current HTTP request, as the application needs it. Implemented in WebApi.</summary>
public interface IRequestContext
{
    string? IpAddress { get; }

    /// <summary><c>X-Client-User-Agent</c> (the browser's, forwarded by Facility) or else the request's User-Agent.</summary>
    string? UserAgent { get; }

    string? Path { get; }

    /// <summary>Bearer header or the token cookie.</summary>
    string? AccessToken { get; }

    /// <summary>The signed-in panel user, once the panel authorization filter resolved the token.</summary>
    Guid? CurrentUserId { get; }
}
