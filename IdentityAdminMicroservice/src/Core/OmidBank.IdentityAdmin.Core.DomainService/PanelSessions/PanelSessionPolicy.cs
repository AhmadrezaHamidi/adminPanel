using OmidBank.IdentityAdmin.Core.Domain.Common;
using OmidBank.IdentityAdmin.Core.Domain.PanelSessions;
using OmidBank.IdentityAdmin.Core.Domain.PanelUsers;

namespace OmidBank.IdentityAdmin.Core.DomainService.PanelSessions;

public sealed class PanelSessionPolicy : IPanelSessionPolicy
{
    public SessionOpening Open(
        PanelUser user,
        IReadOnlyCollection<PanelSession> activeSessions,
        TokenHash tokenHash,
        DeviceFingerprint device,
        string? ipAddress,
        TimeSpan lifetime,
        int maxSessions,
        DateTime now)
    {
        ArgumentNullException.ThrowIfNull(user);
        ArgumentNullException.ThrowIfNull(activeSessions);
        ArgumentOutOfRangeException.ThrowIfLessThan(maxSessions, 1);
        user.EnsureCanLogIn();

        var mine = activeSessions.Where(session => session.PanelUserId == user.BusinessId && session.IsActiveAt(now));
        var keep = maxSessions - 1;
        var ended = mine
            .OrderByDescending(session => session.StartedAt)
            .Skip(keep)
            .Where(session => session.End(ESessionEndReason.ConcurrentLimit, now))
            .ToList();

        user.RecordLogin(now);
        var session = PanelSession.Start(user.BusinessId, tokenHash, device, ipAddress, lifetime, now);
        return new SessionOpening(session, ended);
    }

    public IReadOnlyList<PanelSession> EndAll(IEnumerable<PanelSession> sessions, ESessionEndReason reason, DateTime now)
    {
        ArgumentNullException.ThrowIfNull(sessions);
        return sessions.Where(session => session.End(reason, now)).ToList();
    }
}
