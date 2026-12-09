namespace OmidBank.BackOffice.Identity.Core.Domain.OtpThrottles;

/// <summary>
/// سقف‌های کد پیامکی برای هر کاربر (<see cref="OtpThrottle"/>). لایه Application آن را از تنظیمات <c>Login:Otp*</c> می‌سازد.
/// عدد صفر یا منفی برای <see cref="MaxWrongCodes"/> یا <see cref="MaxSmsPerDay"/> یعنی آن سقف خاموش است.
/// </summary>
public sealed record OtpThrottlePolicy(int MaxWrongCodes, TimeSpan WrongCodesWindow, TimeSpan LockDuration, int MaxSmsPerDay)
{
    /// <summary>۱۰ کد اشتباه در ۱ ساعت → ۳۰ دقیقه قفل؛ حداکثر ۱۰ پیامک در روز.</summary>
    public static OtpThrottlePolicy Default { get; } = new(10, TimeSpan.FromMinutes(60), TimeSpan.FromMinutes(30), 10);
}
