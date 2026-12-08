namespace OmidBank.BackOffice.Identity.Core.Domain.SecurityEvents;

/// <summary>
/// منبع رویداد: اطلاعات درخواست HTTP و ادمین واردشده (اگر باشد).
/// برای رویدادی که از درخواست HTTP نمی‌آید (مثلاً کار زمان‌بندی‌شده) از <see cref="None"/> استفاده کنید.
/// </summary>
public sealed record SecurityEventContext(string? IpAddress, string? UserAgent, string? Path, Guid? ActorUserId)
{
    public static readonly SecurityEventContext None = new(null, null, null, null);
}
