using OmidBank.BackOffice.Identity.Core.Domain.Common;

namespace OmidBank.BackOffice.Identity.Core.Domain.PanelSessions;

/// <summary>
/// نشست بسته شد (خروج، ورود جدید، تغییر رمز، غیرفعال‌سازی، تغییر دسترسی یا ادمین). بعد از ذخیره منتشر می‌شود تا
/// سرویس‌های دیگر کش توکن‌های این کاربر را همان لحظه پاک کنند.
/// </summary>
public sealed record PanelSessionEnded(Guid SessionId, Guid PanelUserId, ESessionEndReason Reason, DateTime OccurredAt)
    : IDomainEvent;
