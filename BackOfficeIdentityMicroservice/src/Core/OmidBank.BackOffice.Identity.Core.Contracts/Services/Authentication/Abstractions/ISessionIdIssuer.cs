using OmidBank.BackOffice.Identity.Core.Contracts.Services.Authentication.Models;

namespace OmidBank.BackOffice.Identity.Core.Contracts.Services.Authentication.Abstractions;

/// <summary>
/// Session-based login: the browser only gets a random session id in an HttpOnly cookie; there is no token.
/// Whether it still works is decided by its <c>PanelSession</c> in the database.
/// </summary>
public interface ISessionIdIssuer
{
    IssuedSession Issue(TimeSpan lifetime, DateTime now);

    /// <summary>
    /// Shape check only (length and alphabet), so a made-up value never reaches the database.
    /// </summary>
    bool IsWellFormed(string? sessionId);
}
