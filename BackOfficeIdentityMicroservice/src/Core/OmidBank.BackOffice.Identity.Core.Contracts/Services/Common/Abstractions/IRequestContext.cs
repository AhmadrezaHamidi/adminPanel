namespace OmidBank.BackOffice.Identity.Core.Contracts.Services.Common.Abstractions;

/// <summary>The current HTTP request, as the application needs it. Implemented in WebApi.</summary>
public interface IRequestContext
{
    string? IpAddress { get; }

    /// <summary><c>X-Client-User-Agent</c> (the browser's, forwarded by Facility) or else the request's User-Agent.</summary>
    string? UserAgent { get; }

    string? Path { get; }

    /// <summary>The session id from the HttpOnly session cookie (no Bearer token any more).</summary>
    string? SessionId { get; }

    /// <summary>The signed-in panel user, once the panel authorization filter resolved the session.</summary>
    Guid? CurrentUserId { get; }
}
