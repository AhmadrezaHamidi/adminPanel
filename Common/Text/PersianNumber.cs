using System.Globalization;

namespace OmidBank.Common.Text;

/// <summary>عدد با جداکنندهٔ هزارگان و ارقام فارسی برای پیام‌های خطا.</summary>
public static class PersianNumber
{
    private static readonly string Digits = "۰۱۲۳۴۵۶۷۸۹";

    public static string Of(long value) => Persian(value.ToString("#,0", CultureInfo.InvariantCulture));

    /// <summary>تعداد توکن (تا سه رقم اعشار، بدون صفر اضافه).</summary>
    public static string Of(decimal value) => Persian(value.ToString("#,0.###", CultureInfo.InvariantCulture));

    /// <summary>رقم‌های لاتین یک متن (مثل پیش‌شمارهٔ ۰۲۱) را فارسی می‌کند.</summary>
    public static string Of(string text) => Persian(text);

    private static string Persian(string latin) =>
        new(latin.Select(c => c switch
        {
            >= '0' and <= '9' => Digits[c - '0'],
            ',' => '٬',
            '.' => '٫',
            _ => c,
        }).ToArray());

    /// <summary>مبلغ ریالی با قالب داده‌شده؛ قالب از منابع پروژهٔ مصرف‌کننده می‌آید.</summary>
    public static string Rial(long value, string template) => string.Format(CultureInfo.InvariantCulture, template, Of(value));
}
