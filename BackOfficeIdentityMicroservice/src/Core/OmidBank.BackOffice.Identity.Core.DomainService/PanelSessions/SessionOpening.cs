using OmidBank.BackOffice.Identity.Core.Domain.PanelSessions;

namespace OmidBank.BackOffice.Identity.Core.DomainService.PanelSessions;

/// <summary>نتیجه باز کردن نشست: نشست جدید و نشست‌های قدیمی‌تری که بیرون کرد (باید با هم ذخیره شوند).</summary>
public sealed record SessionOpening(PanelSession Session, IReadOnlyList<PanelSession> Ended);
