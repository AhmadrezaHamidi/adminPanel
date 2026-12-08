namespace OmidBank.Common.Iran;

/// <summary>Sheba (Iranian IBAN): 24 digits after IR, checked with mod 97.</summary>
public static class ShebaRule
{
    /// <summary>
    /// The 24 digits of a sheba: accepts it with or without the "IR" prefix, with spaces or Persian digits.
    /// </summary>
    public static string Normalize(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return string.Empty;
        var chars = value.Where(ch => !char.IsWhiteSpace(ch) && ch != '-')
            .Select(ch => ch is >= '۰' and <= '۹' ? (char)('0' + (ch - '۰')) : ch is >= '٠' and <= '٩' ? (char)('0' + (ch - '٠')) : ch);
        var text = new string(chars.ToArray());
        return text.StartsWith("IR", StringComparison.OrdinalIgnoreCase) ? text[2..] : text;
    }

    public static bool IsValid(string? digits)
    {
        if (digits is not { Length: 24 } || !digits.All(char.IsAsciiDigit)) return false;
        // IR = 18 27; the first four characters (IRkk) move to the end.
        var rearranged = digits[2..] + "1827" + digits[..2];
        var remainder = 0;
        foreach (var ch in rearranged) remainder = (remainder * 10 + (ch - '0')) % 97;
        return remainder == 1;
    }
}
