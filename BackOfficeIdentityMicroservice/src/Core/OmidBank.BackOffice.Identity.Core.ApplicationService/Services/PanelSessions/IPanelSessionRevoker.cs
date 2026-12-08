using OmidBank.BackOffice.Identity.Core.Domain.PanelSessions;
using OmidBank.BackOffice.Identity.Core.Domain.PanelUsers;

namespace OmidBank.BackOffice.Identity.Core.ApplicationService.Services.PanelSessions;

/// <summary>
/// Domain fix 5: the one place that ends a user's sessions after a change to the user's password, status or access,
/// and records it as a security event. Every service calls this instead of its own copy, so no path can forget one
/// half. The caller saves everything in its own <c>SaveChanges</c>.
/// </summary>
public interface IPanelSessionRevoker
{
    /// <summary>Ends every active session of <paramref name="user"/>; returns how many ended now.</summary>
    Task<int> EndAllAsync(PanelUser user, ESessionEndReason reason, DateTime now, CancellationToken ct);
}
