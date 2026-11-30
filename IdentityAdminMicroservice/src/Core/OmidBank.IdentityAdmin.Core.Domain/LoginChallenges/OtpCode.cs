using OmidBank.IdentityAdmin.Core.Domain.LoginChallenges.Exceptions;

namespace OmidBank.IdentityAdmin.Core.Domain.LoginChallenges;

/// <summary>The SMS code: 4 to 8 digits. Only its hash is kept on the challenge.</summary>
public sealed class OtpCode
{
    private OtpCode(string value)
    {
        Value = value;
    }

    public string Value { get; }

    public static OtpCode Of(string? value)
    {
        var code = (value ?? string.Empty).Trim();
        if (code.Length is < 4 or > 8 || !code.All(char.IsAsciiDigit))
            throw new OtpCodeFormatException();

        return new OtpCode(code);
    }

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
