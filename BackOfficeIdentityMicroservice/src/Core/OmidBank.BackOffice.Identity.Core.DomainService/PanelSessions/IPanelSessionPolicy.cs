using OmidBank.BackOffice.Identity.Core.Domain.Common;
using OmidBank.BackOffice.Identity.Core.Domain.PanelSessions;
using OmidBank.BackOffice.Identity.Core.Domain.PanelUsers;

namespace OmidBank.BackOffice.Identity.Core.DomainService.PanelSessions;

/// <summary>
/// Domain Service برای قواعدی که بین کاربر و نشست‌هایش مشترک است. فراخواننده کاربر و همه نشست‌های برگشتی را در یک
/// <c>SaveChanges</c> ذخیره می‌کند.
/// </summary>
public interface IPanelSessionPolicy
{
    /// <summary>
    /// باز کردن نشست برای کاربری که هر دو مرحله ورود را گذرانده (کاربر غیرفعال رد می‌شود) و ثبت زمان ورود.
    /// پنتست WSTG-SESS-09: با نشست جدید فقط <paramref name="maxSessions"/> نشست جدیدتر می‌ماند و قدیمی‌ترها با
    /// <see cref="ESessionEndReason.ConcurrentLimit"/> بسته می‌شوند.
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

    /// <summary>همه نشست‌های داده‌شده را می‌بندد و فقط آن‌هایی را برمی‌گرداند که همین الان بسته شدند (نه آن‌هایی که از قبل بسته بودند).</summary>
    IReadOnlyList<PanelSession> EndAll(IEnumerable<PanelSession> sessions, ESessionEndReason reason, DateTime now);
}
