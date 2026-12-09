using OmidBank.BackOffice.Identity.Core.Domain.Common;
using OmidBank.BackOffice.Identity.Core.Domain.PanelSessions.Exceptions;

namespace OmidBank.BackOffice.Identity.Core.Domain.PanelSessions;

/// <summary>
/// نشست: یک ورود کاربر پنل (یک توکن دسترسی). جایگزین کلیدهای Redis قدیمی TosanUserSessionId، SessionDevice و
/// PanelSessions در Identity است.
/// <para>
/// قواعد ثابت:
/// <list type="bullet">
/// <item>توکن فقط وقتی کار می‌کند که نشست باز باشد، منقضی نشده باشد و از همان دستگاه ورود استفاده شود (پنتست WSTG-SESS-07).</item>
/// <item>نشست بسته‌شده دوباره باز نمی‌شود و اولین علت بسته شدن حفظ می‌شود.</item>
/// <item>فقط هش توکن ذخیره می‌شود، نه خود توکن.</item>
/// </list>
/// </para>
/// </summary>
public class PanelSession : AggregateRoot<Guid>, IHasDomainEvents
{
    private readonly DomainEvents _events = new();

    /// <summary>رویدادهای بعد از آخرین ذخیره (<see cref="IHasDomainEvents"/>).</summary>
    public IReadOnlyList<IDomainEvent> DomainEvents => _events.Items;

    public void ClearDomainEvents() => _events.Clear();

    public const int IpAddressMaxLength = 45;

    /// <summary>
    /// <see cref="LastSeenAt"/> حداکثر یک بار در این بازه (یا یک‌چهارم idle timeout اگر کوتاه‌تر باشد) جلو می‌رود تا
    /// برای هر درخواست یک write به دیتابیس نزنیم. پس بیکاری واقعی تا این مقدار کمتر از تنظیمات حساب می‌شود.
    /// </summary>
    public static readonly TimeSpan TouchInterval = TimeSpan.FromMinutes(1);

    /// <summary>Id کاربر صاحب نشست.</summary>
    public Guid PanelUserId { get; private set; }

    /// <summary>هش توکن دسترسی؛ در هر درخواست با هش توکن رسیده مقایسه می‌شود.</summary>
    public TokenHash TokenHash { get; private set; } = default!;

    /// <summary>دستگاهی که وارد شده؛ درخواست از دستگاه دیگر رد می‌شود.</summary>
    public DeviceFingerprint Device { get; private set; } = default!;

    /// <summary>IP هنگام ورود، فقط برای گزارش (در بررسی دستگاه استفاده نمی‌شود).</summary>
    public string? IpAddress { get; private set; }

    public DateTime StartedAt { get; private set; }

    /// <summary>پایان عمر نشست: زمان شروع + lifetime تنظیمات.</summary>
    public DateTime ExpiresAt { get; private set; }

    /// <summary>آخرین درخواست موفق (idle timeout)؛ هنگام ورود = <see cref="StartedAt"/>.</summary>
    public DateTime LastSeenAt { get; private set; }

    /// <summary>Step-up (تأیید دوباره با رمز) تا این زمان معتبر است؛ خالی = انجام نشده.</summary>
    public DateTime? StepUpUntil { get; private set; }

    public EPanelSessionStatus Status { get; private set; }

    public DateTime? EndedAt { get; private set; }

    /// <summary>علت بسته شدن؛ برای نشست باز <c>null</c>.</summary>
    public ESessionEndReason? EndReason { get; private set; }

    private PanelSession()
    {
    }

    /// <summary>
    /// شروع نشست بعد از هر دو مرحله ورود. مستقیم صدا نزنید: <c>IPanelSessionPolicy.Open</c> سقف نشست هم‌زمان را هم
    /// اعمال می‌کند. IP بلندتر از <see cref="IpAddressMaxLength"/> کوتاه می‌شود.
    /// </summary>
    public static PanelSession Start(
        Guid panelUserId,
        TokenHash tokenHash,
        DeviceFingerprint device,
        string? ipAddress,
        TimeSpan lifetime,
        DateTime now)
    {
        ArgumentNullException.ThrowIfNull(tokenHash);
        ArgumentNullException.ThrowIfNull(device);
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(lifetime, TimeSpan.Zero);

        return new PanelSession
        {
            PanelUserId = BusinessIds.Require(panelUserId),
            TokenHash = tokenHash,
            Device = device,
            IpAddress = ipAddress is { Length: > IpAddressMaxLength } ip ? ip[..IpAddressMaxLength] : ipAddress,
            StartedAt = now,
            ExpiresAt = now.Add(lifetime),
            LastSeenAt = now,
            Status = EPanelSessionStatus.Active,
            CreatedAt = now,
            ModifiedAt = now
        };
    }

    /// <summary>بازسازی از دیتابیس بدون اعتبارسنجی دوباره. Domain fix 10: <c>internal</c> است تا فقط لایه EF و تست‌ها (InternalsVisibleTo) آن را صدا بزنند و لایه Application نتواند قواعد ساخت را دور بزند.</summary>
    internal static PanelSession Reconstitute(
        Guid id,
        Guid panelUserId,
        TokenHash tokenHash,
        DeviceFingerprint device,
        string? ipAddress,
        DateTime startedAt,
        DateTime expiresAt,
        DateTime lastSeenAt,
        DateTime? stepUpUntil,
        EPanelSessionStatus status,
        DateTime? endedAt,
        ESessionEndReason? endReason,
        DateTime createdAt,
        DateTime modifiedAt) =>
        new()
        {
            Id = BusinessIds.Require(id),
            PanelUserId = panelUserId,
            TokenHash = tokenHash,
            Device = device,
            IpAddress = ipAddress,
            StartedAt = startedAt,
            ExpiresAt = expiresAt,
            LastSeenAt = lastSeenAt,
            StepUpUntil = stepUpUntil,
            Status = status,
            EndedAt = endedAt,
            EndReason = endReason,
            CreatedAt = createdAt,
            ModifiedAt = modifiedAt
        };

    /// <summary>پس از رمز درست، کارهای حساس تا <paramref name="validity"/> مجاز می‌شوند.</summary>
    public void MarkStepUp(TimeSpan validity, DateTime now)
    {
        StepUpUntil = now + validity;
        ModifiedAt = now;
    }

    public bool HasStepUp(DateTime now) => StepUpUntil is { } until && now < until;

    /// <summary>باز است و هنوز منقضی نشده؛ بدون بررسی دستگاه و بدون exception.</summary>
    public bool IsActiveAt(DateTime now) => Status == EPanelSessionStatus.Active && now < ExpiresAt;

    /// <summary>
    /// در هر درخواست: نشست باز، منقضی‌نشده و از همان دستگاه. به ترتیب خطاهای
    /// <see cref="PanelSessionRevokedException"/>، <see cref="PanelSessionExpiredException"/> و
    /// <see cref="PanelSessionDeviceMismatchException"/>.
    /// </summary>
    public void EnsureUsableFrom(DeviceFingerprint device, DateTime now)
    {
        if (Status != EPanelSessionStatus.Active)
            throw new PanelSessionRevokedException();
        if (now >= ExpiresAt)
            throw new PanelSessionExpiredException();
        if (device != Device)
            throw new PanelSessionDeviceMismatchException();
    }

    /// <summary>
    /// پنتست: idle timeout. اگر نشست باز از <see cref="LastSeenAt"/> به اندازهٔ <paramref name="idleTimeout"/> بیکار
    /// مانده، با علت <see cref="ESessionEndReason.IdleTimeout"/> بسته می‌شود و <c>true</c> برمی‌گرداند.
    /// <paramref name="idleTimeout"/> صفر یا منفی یعنی خاموش.
    /// </summary>
    public bool EndIfIdle(TimeSpan idleTimeout, DateTime now) =>
        idleTimeout > TimeSpan.Zero
        && Status == EPanelSessionStatus.Active
        && now - LastSeenAt >= idleTimeout
        && End(ESessionEndReason.IdleTimeout, now);

    /// <summary>
    /// ثبت فعالیت بعد از یک درخواست موفق. فقط وقتی <see cref="LastSeenAt"/> را جلو می‌برد که بیش از
    /// <see cref="TouchInterval"/> (و برای idle timeout کوتاه، بیش از یک‌چهارم آن) گذشته باشد؛ وگرنه با idle timeout
    /// یک دقیقه‌ای، کاربر فعال هم بیرون می‌افتاد. <c>true</c> یعنی تغییر کرد و باید ذخیره شود.
    /// </summary>
    public bool Touch(TimeSpan idleTimeout, DateTime now)
    {
        var interval = idleTimeout > TimeSpan.Zero && idleTimeout / 4 < TouchInterval ? idleTimeout / 4 : TouchInterval;
        if (Status != EPanelSessionStatus.Active || now - LastSeenAt < interval)
            return false;

        LastSeenAt = now;
        ModifiedAt = now;
        return true;
    }

    /// <summary>
    /// بستن نشست. برای نشستی که قبلاً بسته شده کاری نمی‌کند و <c>false</c> برمی‌گرداند تا اولین علت حفظ شود؛
    /// <c>true</c> یعنی همین الان بسته شد (فقط برای این‌ها رویداد امنیتی ثبت می‌شود).
    /// </summary>
    public bool End(ESessionEndReason reason, DateTime now)
    {
        if (Status != EPanelSessionStatus.Active)
            return false;

        Status = EPanelSessionStatus.Ended;
        EndReason = reason;
        EndedAt = now;
        ModifiedAt = now;
        _events.Raise(new PanelSessionEnded(Id, PanelUserId, reason, now));
        return true;
    }
}
