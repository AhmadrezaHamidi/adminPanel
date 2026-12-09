using System.Security.Cryptography;
using System.Text;
using OmidBank.BackOffice.Identity.Core.Domain.Common;
using OmidBank.BackOffice.Identity.Core.Domain.LoginChallenges.Exceptions;
using OmidBank.BackOffice.Identity.Core.Domain.PanelUsers;
using OmidBank.BackOffice.Identity.Core.Domain.PanelUsers.Exceptions;

namespace OmidBank.BackOffice.Identity.Core.Domain.LoginChallenges;

/// <summary>
/// مرحله دوم ورود با کد پیامکی (پنتست WSTG-AUTH-06). مرحله رمز یک challenge باز می‌کند (<c>Id</c> آن همان
/// <c>otpTracker</c> است که کلاینت می‌گیرد) و کد پیامکی آن را کامل می‌کند.
/// <para>
/// قواعد ثابت:
/// <list type="bullet">
/// <item>به دستگاه مرحله رمز بسته است؛ از دستگاه دیگر «منقضی» دیده می‌شود.</item>
/// <item>کد پیامکی همیشه اول است. کاربری که رمز موقت یا منقضی دارد، بعد از کد درست فقط می‌تواند روی همین challenge رمز
/// را عوض کند (<see cref="MarkPasswordChanged"/>)؛ بدون کد درست تغییر رمز ممکن نیست (بررسی امنیتی ورود، بند ۳).</item>
/// <item>فاصله ارسال‌ها دست‌کم <see cref="ResendInterval"/> و حداکثر <see cref="MaxSends"/> ارسال.</item>
/// <item>حداکثر <see cref="MaxFails"/> کد اشتباه برای کل challenge؛ بعد قفل می‌شود.</item>
/// <item>کد <see cref="CodeLifetime"/> و کل challenge <see cref="Lifetime"/> اعتبار دارد و فقط یک بار مصرف می‌شود.</item>
/// <item>فقط هش کد (با نمک شناسه challenge) ذخیره می‌شود.</item>
/// </list>
/// </para>
/// </summary>
public class LoginChallenge : AggregateRoot<Guid>
{
    /// <summary>
    /// Domain fix 4: سقف کد اشتباه برای کل challenge است، نه برای هر کد. ارسال دوباره فرصت حدس تازه نمی‌دهد، پس ۵
    /// ارسال به ۲۵ حدس تبدیل نمی‌شود.
    /// </summary>
    public const int MaxFails = 5;
    /// <summary>حداکثر ارسال کد (اولین ارسال + ارسال‌های دوباره) برای یک challenge.</summary>
    public const int MaxSends = 5;
    /// <summary>کمترین فاصله بین دو ارسال.</summary>
    public static readonly TimeSpan ResendInterval = TimeSpan.FromSeconds(60);
    /// <summary>اعتبار هر کد از لحظه ارسال.</summary>
    public static readonly TimeSpan CodeLifetime = TimeSpan.FromMinutes(3);
    /// <summary>اعتبار کل challenge از مرحله رمز؛ بعد از آن باید از اول وارد شد.</summary>
    public static readonly TimeSpan Lifetime = TimeSpan.FromMinutes(30);

    /// <summary>Id کاربری که رمزش درست بود.</summary>
    public Guid PanelUserId { get; private set; }

    /// <summary>موبایل کاربر در لحظه باز شدن challenge؛ کد به این شماره می‌رود.</summary>
    public Msisdn Mobile { get; private set; } = default!;

    public DeviceFingerprint Device { get; private set; } = default!;

    /// <summary>کاربر رمز موقت یا منقضی دارد و بعد از کد درست باید آن را عوض کند.</summary>
    public bool RequiresPasswordChange { get; private set; }

    public DateTime? PasswordChangedAt { get; private set; }

    /// <summary>هش کد فعلی؛ پیش از اولین ارسال و بعد از تکمیل یا قفل <c>null</c>.</summary>
    public string? CodeHash { get; private set; }

    public DateTime? CodeExpiresAt { get; private set; }

    /// <summary>تعداد کد اشتباه در کل challenge (با ارسال دوباره صفر نمی‌شود).</summary>
    public int Fails { get; private set; }

    /// <summary>تعداد کدهای ارسال‌شده.</summary>
    public int Sends { get; private set; }

    public DateTime? LastSentAt { get; private set; }

    public DateTime ExpiresAt { get; private set; }

    public ELoginChallengeStatus Status { get; private set; }

    public DateTime? CompletedAt { get; private set; }

    private LoginChallenge()
    {
    }

    /// <summary>رمز درست بود: مرحله دوم را برای این کاربر روی این دستگاه باز می‌کند. کاربر غیرفعال <see cref="PanelUserInactiveException"/> می‌گیرد.</summary>
    public static LoginChallenge Open(PanelUser user, DeviceFingerprint device, DateTime now)
    {
        ArgumentNullException.ThrowIfNull(user);
        ArgumentNullException.ThrowIfNull(device);
        user.EnsureCanLogIn();

        return new LoginChallenge
        {
            PanelUserId = user.Id,
            Mobile = user.Mobile,
            Device = device,
            RequiresPasswordChange = user.MustChangePassword,
            ExpiresAt = now.Add(Lifetime),
            Status = ELoginChallengeStatus.Pending,
            CreatedAt = now,
            ModifiedAt = now
        };
    }

    /// <summary>بازسازی از دیتابیس بدون اعتبارسنجی دوباره. Domain fix 10: <c>internal</c> است تا فقط لایه EF و تست‌ها (InternalsVisibleTo) آن را صدا بزنند و لایه Application نتواند قواعد ساخت را دور بزند.</summary>
    internal static LoginChallenge Reconstitute(
        Guid id,
        Guid panelUserId,
        Msisdn mobile,
        DeviceFingerprint device,
        bool requiresPasswordChange,
        DateTime? passwordChangedAt,
        string? codeHash,
        DateTime? codeExpiresAt,
        int fails,
        int sends,
        DateTime? lastSentAt,
        DateTime expiresAt,
        ELoginChallengeStatus status,
        DateTime? completedAt,
        DateTime createdAt,
        DateTime modifiedAt) =>
        new()
        {
            Id = BusinessIds.Require(id),
            PanelUserId = panelUserId,
            Mobile = mobile,
            Device = device,
            RequiresPasswordChange = requiresPasswordChange,
            PasswordChangedAt = passwordChangedAt,
            CodeHash = codeHash,
            CodeExpiresAt = codeExpiresAt,
            Fails = fails,
            Sends = sends,
            LastSentAt = lastSentAt,
            ExpiresAt = expiresAt,
            Status = status,
            CompletedAt = completedAt,
            CreatedAt = createdAt,
            ModifiedAt = modifiedAt
        };

    /// <summary>
    /// در انتظار، منقضی‌نشده و از همان دستگاه. هر حالت دیگر فقط <see cref="LoginChallengeExpiredException"/> می‌دهد
    /// («از اول وارد شوید») تا علت دقیق به مهاجم گفته نشود.
    /// </summary>
    public void EnsureOpenFrom(DeviceFingerprint device, DateTime now)
    {
        if (Status != ELoginChallengeStatus.Pending || now >= ExpiresAt || device != Device)
            throw new LoginChallengeExpiredException();
    }

    /// <summary>
    /// کاربر رمز موقت را روی همین challenge عوض کرد و challenge کامل می‌شود (یک بار مصرف). فقط بعد از کد درست
    /// (<see cref="ELoginChallengeStatus.CodeVerified"/>)، پیش از انقضا و از همان دستگاه. پیش از کد درست
    /// <see cref="LoginOtpRequiredException"/>؛ کاربری که رمز موقت ندارد <see cref="PasswordChangeNotRequiredException"/>؛
    /// هر حالت دیگر <see cref="LoginChallengeExpiredException"/>.
    /// </summary>
    public void MarkPasswordChanged(DeviceFingerprint device, DateTime now)
    {
        if (now >= ExpiresAt || device != Device)
            throw new LoginChallengeExpiredException();
        if (!RequiresPasswordChange)
            throw new PasswordChangeNotRequiredException();
        if (Status == ELoginChallengeStatus.Pending)
            throw new LoginOtpRequiredException();
        if (Status != ELoginChallengeStatus.CodeVerified)
            throw new LoginChallengeExpiredException();

        PasswordChangedAt = now;
        Status = ELoginChallengeStatus.Completed;
        CompletedAt = now;
        ModifiedAt = now;
    }

    /// <summary>
    /// اولین ارسال و هر ارسال دوباره: دست‌کم <see cref="ResendInterval"/> فاصله و حداکثر <see cref="MaxSends"/> بار.
    /// کد جدید جای کد قبلی را می‌گیرد ولی <see cref="Fails"/> صفر نمی‌شود (Domain fix 4).
    /// </summary>
    public void SendCode(OtpCode code, DeviceFingerprint device, DateTime now)
    {
        ArgumentNullException.ThrowIfNull(code);
        EnsureOpenFrom(device, now);
        if (Sends >= MaxSends)
            throw new OtpSendLimitException();
        if (LastSentAt is { } last && now - last < ResendInterval)
            throw new OtpResendTooSoonException((int)Math.Ceiling((ResendInterval - (now - last)).TotalSeconds));

        CodeHash = HashOf(code.Value);
        CodeExpiresAt = now.Add(CodeLifetime);
        Sends++;
        LastSentAt = now;
        ModifiedAt = now;
    }

    /// <summary>
    /// کد درست و به‌موقع: challenge کامل می‌شود (یک بار مصرف)؛ اگر کاربر باید رمز را عوض کند، به
    /// <see cref="ELoginChallengeStatus.CodeVerified"/> می‌رود و فقط تغییر رمز روی آن مجاز است. کد اشتباه، با قالب نادرست یا دیر: یک تلاش ناموفق؛
    /// تلاش <see cref="MaxFails"/>ام challenge را قفل می‌کند. مقایسه در زمان ثابت انجام می‌شود (FixedTimeEquals).
    /// نتیجه برگردانده می‌شود، نه exception، تا شمارنده ذخیره شود.
    /// </summary>
    public ELoginChallengeVerification Verify(string? code, DeviceFingerprint device, DateTime now)
    {
        EnsureOpenFrom(device, now);
        if (CodeHash is null)
            throw new OtpNotSentException();

        var right = OtpCode.TryOf(code, out var otp)
                    && CodeExpiresAt is { } expires && now < expires
                    && CryptographicOperations.FixedTimeEquals(
                        Encoding.ASCII.GetBytes(HashOf(otp!.Value)),
                        Encoding.ASCII.GetBytes(CodeHash));

        ModifiedAt = now;
        if (right)
        {
            CodeHash = null;
            if (RequiresPasswordChange)
            {
                Status = ELoginChallengeStatus.CodeVerified;
                return ELoginChallengeVerification.PasswordChangeRequired;
            }

            Status = ELoginChallengeStatus.Completed;
            CompletedAt = now;
            return ELoginChallengeVerification.Verified;
        }

        Fails++;
        if (Fails < MaxFails)
            return ELoginChallengeVerification.Wrong;

        Status = ELoginChallengeStatus.Locked;
        CodeHash = null;
        return ELoginChallengeVerification.Locked;
    }

    /// <summary>SHA-256 با نمک شناسه challenge؛ یک کد یکسان روی دو challenge دو هش متفاوت دارد.</summary>
    private string HashOf(string code) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes($"{Id:N}:{code}")));
}
