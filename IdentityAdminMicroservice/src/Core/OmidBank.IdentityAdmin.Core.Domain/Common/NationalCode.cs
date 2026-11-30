using OmidBank.IdentityAdmin.Core.Domain.Common.Exceptions;

namespace OmidBank.IdentityAdmin.Core.Domain.Common;

/// <summary>Iranian national code (کد ملی): 10 digits with a check digit; all-same digits are refused.</summary>
public sealed record NationalCode
{
    private NationalCode(string value)
    {
        Value = value;
    }

    public string Value { get; }

    public static NationalCode Of(string? value)
    {
        var code = (value ?? string.Empty).Trim();
        if (!IsValid(code))
            throw new NationalCodeInvalidException();

        return new NationalCode(code);
    }

    /// <summary>Stored values are not checked again (old rows may predate the check digit rule).</summary>
    public static NationalCode Reconstitute(string value) => new(value);

    public static bool IsValid(string? code)
    {
        if (code is null || code.Length != 10 || !code.All(char.IsAsciiDigit) || code.Distinct().Count() == 1)
            return false;

        var sum = 0;
        for (var i = 0; i < 9; i++)
            sum += (code[i] - '0') * (10 - i);

        var remainder = sum % 11;
        var check = code[9] - '0';
        return remainder < 2 ? check == remainder : check == 11 - remainder;
    }

    public override string ToString() => Value;
}
