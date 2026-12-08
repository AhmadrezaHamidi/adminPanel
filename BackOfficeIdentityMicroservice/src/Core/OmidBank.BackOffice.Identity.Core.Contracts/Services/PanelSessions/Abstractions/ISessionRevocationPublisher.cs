namespace OmidBank.BackOffice.Identity.Core.Contracts.Services.PanelSessions.Abstractions;

/// <summary>
/// به سرویس‌های دیگر (کتابخانهٔ OmidBank.BackOffice.Identity.Client) خبر می‌دهد که نشست‌های این کاربر بسته شد تا کش دسترسی او را
/// پاک کنند. فقط بعد از ذخیرهٔ موفق صدا زده می‌شود؛ قبل از آن، سرویس دیگر ممکن بود دوباره «فعال» را بخواند و کش کند.
/// </summary>
public interface ISessionRevocationPublisher
{
    Task PublishAsync(Guid panelUserId, CancellationToken ct);
}
