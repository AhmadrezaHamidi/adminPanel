namespace OmidBank.BackOffice.Identity.Core.Domain.LoginChallenges;

/// <summary>
/// نتیجه <see cref="LoginChallenge.Verify"/>. کد اشتباه به صورت نتیجه برمی‌گردد نه exception، چون شمارنده
/// تلاش ناموفق باید ذخیره شود (exception معمولاً تراکنش را بی‌اثر می‌کند).
/// </summary>
public enum ELoginChallengeVerification
{
    /// <summary>کد درست بود؛ challenge کامل شد.</summary>
    Verified = 1,

    /// <summary>کد اشتباه یا منقضی؛ هنوز می‌توان دوباره تلاش کرد.</summary>
    Wrong = 2,

    /// <summary>این تلاش آخرین تلاش مجاز بود و challenge قفل شد.</summary>
    Locked = 3,

    /// <summary>کد درست بود ولی کاربر باید اول رمز را عوض کند؛ challenge در <see cref="ELoginChallengeStatus.CodeVerified"/> می‌ماند.</summary>
    PasswordChangeRequired = 4
}
