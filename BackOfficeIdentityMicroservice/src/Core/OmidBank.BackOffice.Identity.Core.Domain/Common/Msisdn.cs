using OmidBank.BackOffice.Identity.Core.Domain.Common.Exceptions;

namespace OmidBank.BackOffice.Identity.Core.Domain.Common;

/// <summary>
/// شماره موبایل ایران؛ همیشه ۱۱ رقم که با <c>09</c> شروع می‌شود (مثل 09121234567).
/// کد ورود پیامکی به این شماره فرستاده می‌شود.
/// </summary>
public sealed record Msisdn
{
    private Msisdn(string value)
    {
        Value = value;
    }

    public string Value { get; }

    /// <summary>برای نمایش در صفحه ورود: <c>0912***4567</c>؛ شماره کامل به کلاینت برنمی‌گردد.</summary>
    public string Masked => Value.Length == 11 ? $"{Value[..4]}***{Value[^4..]}" : "***";

    /// <summary>
    /// فاصله و خط تیره حذف و پیشوندهای <c>+98</c>، <c>0098</c> و <c>98</c> به <c>0</c> تبدیل می‌شوند؛
    /// نتیجه نامعتبر <see cref="MsisdnInvalidException"/> می‌دهد.
    /// </summary>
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

    /// <summary>بازسازی از دیتابیس بدون اعتبارسنجی دوباره. Domain fix 10: <c>internal</c> است تا فقط لایه EF و تست‌ها (InternalsVisibleTo) آن را صدا بزنند و لایه Application نتواند قواعد ساخت را دور بزند.</summary>
    internal static Msisdn Reconstitute(string value) => new(value);

    public override string ToString() => Value;
}
