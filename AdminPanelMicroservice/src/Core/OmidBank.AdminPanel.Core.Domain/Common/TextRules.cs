namespace OmidBank.AdminPanel.Core.Domain.Common;

/// <summary>قواعد مشترک فیلدهای متنی اختیاری دامنه.</summary>
internal static class TextRules
{
    /// <summary>متن Trim‌شده، یا <c>null</c> برای ورودی خالی یا فقط فاصله.</summary>
    public static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    /// <summary>متن اختیاری Trim‌شده که از <paramref name="maxLength"/> بلندتر نیست؛ وگرنه خطای <paramref name="tooLong"/> پرتاب می‌شود.</summary>
    public static string? Optional(string? value, int maxLength, Func<Exception> tooLong)
    {
        var text = Clean(value);
        if (text is not null && text.Length > maxLength)
            throw tooLong();

        return text;
    }
}
