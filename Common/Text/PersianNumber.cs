using System.Globalization;

namespace OmidBank.Common.Text;

/// <summary>Numbers with thousands separators and Persian digits, for user-facing messages.</summary>
public static class PersianNumber
{
    private static readonly string Digits = "۰۱۲۳۴۵۶۷۸۹";

    public static string Of(long value) => Persian(value.ToString("#,0", CultureInfo.InvariantCulture));

    /// <summary>A decimal with up to three fraction digits and no trailing zeros.</summary>
    public static string Of(decimal value) => Persian(value.ToString("#,0.###", CultureInfo.InvariantCulture));

    /// <summary>Turns the Latin digits of a text (such as an area code) into Persian digits.</summary>
    public static string Of(string text) => Persian(text);

    private static string Persian(string latin) =>
        new(latin.Select(c => c switch
        {
            >= '0' and <= '9' => Digits[c - '0'],
            ',' => '٬',
            '.' => '٫',
            _ => c,
        }).ToArray());

    /// <summary>A Rial amount in the given template; the template comes from the calling project's resources.</summary>
    public static string Rial(long value, string template) => string.Format(CultureInfo.InvariantCulture, template, Of(value));
}
