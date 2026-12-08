using OmidBank.BackOffice.Identity.Core.Domain.LoginChallenges.Exceptions;

namespace OmidBank.BackOffice.Identity.Core.Domain.LoginChallenges;

/// <summary>
/// کد پیامکی ورود: ۴ تا ۸ رقم. فقط هش آن روی <see cref="LoginChallenge"/> ذخیره می‌شود و
/// <see cref="ToString"/> عمداً <c>***</c> است.
/// </summary>
public sealed class OtpCode
{
    private OtpCode(string value)
    {
        Value = value;
    }

    public string Value { get; }

    /// <summary>کد با قالب نادرست <see cref="OtpCodeFormatException"/> می‌دهد.</summary>
    public static OtpCode Of(string? value)
    {
        var code = (value ?? string.Empty).Trim();
        if (code.Length is < 4 or > 8 || !code.All(char.IsAsciiDigit))
            throw new OtpCodeFormatException();

        return new OtpCode(code);
    }

    /// <summary>بدون exception؛ کد با قالب نادرست در تأیید فقط یک تلاش ناموفق حساب می‌شود.</summary>
    public static bool TryOf(string? value, out OtpCode? code)
    {
        try
        {
            code = Of(value);
            return true;
        }
        catch (OtpCodeFormatException)
        {
            code = null;
            return false;
        }
    }

    public override string ToString() => "***";
}
