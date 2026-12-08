using OmidBank.BackOffice.Identity.Core.Domain.Common;
using OmidBank.BackOffice.Identity.Core.Domain.PanelSessions;
using OmidBank.BackOffice.Identity.Core.Domain.PanelUsers;

namespace OmidBank.BackOffice.Identity.Core.DomainService.PanelSessions;

/// <summary>پیاده‌سازی <see cref="IPanelSessionPolicy"/>.</summary>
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

        // Domain fix 12: جدیدترین maxSessions - 1 نشست می‌مانند (به‌علاوه نشست جدید = maxSessions) و قدیمی‌ترها بسته
        // می‌شوند. با حلقه ساده، تا بستن نشست یک اثر جانبی پنهان در فیلتر LINQ نباشد.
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

    /// <summary>
    /// هر نشست را می‌بندد و آن‌هایی را برمی‌گرداند که هنوز باز بودند (End برای نشست بسته <c>false</c> است).
    /// اول <c>ToList</c> می‌شود تا ورودی lazy هنگام بستن دوباره ارزیابی نشود.
    /// </summary>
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
