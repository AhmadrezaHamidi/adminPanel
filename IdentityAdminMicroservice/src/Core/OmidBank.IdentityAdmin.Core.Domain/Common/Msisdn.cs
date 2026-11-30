using OmidBank.IdentityAdmin.Core.Domain.Common.Exceptions;

namespace OmidBank.IdentityAdmin.Core.Domain.Common;

/// <summary>Iranian mobile number, kept as 11 digits starting with 09 (e.g. 09121234567).</summary>
public sealed record Msisdn
{
    private Msisdn(string value)
    {
        Value = value;
    }

    public string Value { get; }

    /// <summary>For display and SMS screens: 0912***4567.</summary>
    public string Masked => Value.Length == 11 ? $"{Value[..4]}***{Value[^4..]}" : "***";

    public static Msisdn Of(string? value)
    {
        var normalized = (value ?? string.Empty).Trim().Replace(" ", string.Empty).Replace("-", string.Empty);
        if (normalized.StartsWith("+98", StringComparison.Ordinal))
            normalized = "0" + normalized[3..];
        else if (normalized.StartsWith("0098", StringComparison.Ordinal))
            normalized = "0" + normalized[4..];
        else if (normalized.StartsWith("98", StringComparison.Ordinal) && normalized.Length == 12)
            normalized = "0" + normalized[2..];

        if (normalized.Length != 11 || !normalized.StartsWith("09", StringComparison.Ordinal)
            || !normalized.All(char.IsAsciiDigit))
            throw new MsisdnInvalidException();

        return new Msisdn(normalized);
    }

    /// <summary>Stored values are not checked again.</summary>
    public static Msisdn Reconstitute(string value) => new(value);

    public override string ToString() => Value;
}
