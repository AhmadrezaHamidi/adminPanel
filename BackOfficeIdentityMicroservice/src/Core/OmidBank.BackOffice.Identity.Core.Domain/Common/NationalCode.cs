using OmidBank.BackOffice.Identity.Core.Domain.Common.Exceptions;
using OmidBank.Common.Iran;

namespace OmidBank.BackOffice.Identity.Core.Domain.Common;

/// <summary>کد ملی: ۱۰ رقم با رقم کنترل؛ کدهایی که همه رقم‌هایشان یکی است (مثل 1111111111) رد می‌شوند.</summary>
public sealed record NationalCode
{
    private NationalCode(string value)
    {
        Value = value;
    }

    public string Value { get; }

    /// <summary>کد نامعتبر <see cref="NationalCodeInvalidException"/> می‌دهد.</summary>
    public static NationalCode Of(string? value)
    {
        var code = (value ?? string.Empty).Trim();
        if (!IsValid(code))
            throw new NationalCodeInvalidException();

        return new NationalCode(code);
    }

    /// <summary>بازسازی از دیتابیس بدون اعتبارسنجی دوباره. Domain fix 10: <c>internal</c> است تا فقط لایه EF و تست‌ها (InternalsVisibleTo) آن را صدا بزنند و لایه Application نتواند قواعد ساخت را دور بزند. ردیف‌های قدیمی ممکن است پیش از قاعده رقم کنترل ثبت شده باشند.</summary>
    internal static NationalCode Reconstitute(string value) => new(value);

    /// <summary>
    /// الگوریتم رقم کنترل از <see cref="NationalCodeRule"/> در OmidBank.Common: مجموع رقم i ضرب در (10 - i) برای ۹ رقم اول،
    /// باقی‌مانده بر ۱۱؛ اگر کمتر از ۲ بود رقم کنترل همان باقی‌مانده است، وگرنه 11 منهای باقی‌مانده.
    /// </summary>
    public static bool IsValid(string? code) => NationalCodeRule.IsValid(code);

    public override string ToString() => Value;
}
