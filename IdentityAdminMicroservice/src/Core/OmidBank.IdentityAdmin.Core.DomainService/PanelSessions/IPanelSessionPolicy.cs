using OmidBank.IdentityAdmin.Core.Domain.Common;
using OmidBank.IdentityAdmin.Core.Domain.PanelSessions;
using OmidBank.IdentityAdmin.Core.Domain.PanelUsers;

namespace OmidBank.IdentityAdmin.Core.DomainService.PanelSessions;

/// <summary>
/// Rules that span a user and the user's sessions. The caller saves the user and every returned session in one
/// <c>SaveChanges</c>.
/// </summary>
public interface IPanelSessionPolicy
{
    /// <summary>
    /// Opens a session for a user who passed both login steps. Pentest WSTG-SESS-09: only the newest
    /// <paramref name="maxSessions"/> stay; older ones end with <see cref="ESessionEndReason.ConcurrentLimit"/>.
    /// </summary>
    SessionOpening Open(
        PanelUser user,
        IReadOnlyCollection<PanelSession> activeSessions,
        TokenHash tokenHash,
        DeviceFingerprint device,
        string? ipAddress,
        TimeSpan lifetime,
        int maxSessions,
        DateTime now);

    /// <summary>Ends every active session of the user; returns those that ended now.</summary>
    IReadOnlyList<PanelSession> EndAll(IEnumerable<PanelSession> sessions, ESessionEndReason reason, DateTime now);
}
