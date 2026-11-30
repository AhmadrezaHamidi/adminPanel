using OmidBank.AdminPanel.Core.Domain.Common;
using OmidBank.AdminPanel.Core.Domain.PanelSessions;
using OmidBank.AdminPanel.Core.Domain.PanelUsers;

namespace OmidBank.AdminPanel.Core.DomainService.PanelSessions;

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

        // Domain fix 12: the newest maxSessions - 1 stay; the older ones end. A plain loop, so ending a session is
        // not a side effect hidden inside a LINQ filter.
        var older = activeSessions
            .Where(session => session.PanelUserId == user.BusinessId && session.IsActiveAt(now))
            .OrderByDescending(session => session.StartedAt)
            .Skip(maxSessions - 1);
        var ended = EndEach(older, ESessionEndReason.ConcurrentLimit, now);

        user.RecordLogin(now);
        var session = PanelSession.Start(user.BusinessId, tokenHash, device, ipAddress, lifetime, now);
        return new SessionOpening(session, ended);
    }

    public IReadOnlyList<PanelSession> EndAll(IEnumerable<PanelSession> sessions, ESessionEndReason reason, DateTime now)
    {
        ArgumentNullException.ThrowIfNull(sessions);
        return EndEach(sessions, reason, now);
    }

    /// <summary>Ends each session; returns the ones that were still open (End is <c>false</c> for an ended one).</summary>
    private static List<PanelSession> EndEach(IEnumerable<PanelSession> sessions, ESessionEndReason reason, DateTime now)
    {
        var ended = new List<PanelSession>();
        foreach (var session in sessions.ToList())
        {
            if (session.End(reason, now))
                ended.Add(session);
        }

        return ended;
    }
}
