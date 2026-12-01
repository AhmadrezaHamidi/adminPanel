namespace OmidBank.Common.Iran;

/// <summary>شبا: ۲۴ رقم پس از IR با کنترل mod 97 («شماره شبا معتبر نیست.» در فیگما).</summary>
public static class ShebaRule
{
    /// <summary>
    /// The 24 digits of a sheba as DayaToken takes it: accepts it with or without the "IR" prefix, with spaces or Persian digits.
    /// </summary>
    /// <remarks>۲۴ رقم شبا به شکلی که دایادیاموند می‌گیرد؛ با یا بدون پیشوند IR، با فاصله یا رقم فارسی پذیرفته می‌شود.</remarks>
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
        // IR = 18 27؛ چهار کاراکتر اول (IRkk) به انتها می‌رود.
        var rearranged = digits[2..] + "1827" + digits[..2];
        var remainder = 0;
        foreach (var ch in rearranged) remainder = (remainder * 10 + (ch - '0')) % 97;
        return remainder == 1;
    }
}
