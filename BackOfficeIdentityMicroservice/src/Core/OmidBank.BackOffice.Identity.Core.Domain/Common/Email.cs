using System.Text.RegularExpressions;
using OmidBank.BackOffice.Identity.Core.Domain.Common.Exceptions;

namespace OmidBank.BackOffice.Identity.Core.Domain.Common;

/// <summary>ایمیل کاربر (اختیاری): Trim، حداکثر <see cref="MaxLength"/> کاراکتر و شکل کلی <c>x@y.z</c>.</summary>
public sealed partial record Email
{
    public const int MaxLength = 100;

    private Email(string value)
    {
        Value = value;
    }

    public string Value { get; }

    /// <summary>فیلد اختیاری: ورودی خالی <c>null</c> می‌شود و هر چیز دیگر باید شبیه آدرس ایمیل باشد.</summary>
    public static Email? OfOptional(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return null;

        var email = value.Trim();
        if (email.Length > MaxLength || !Pattern().IsMatch(email))
            throw new EmailInvalidException();

        return new Email(email);
    }

    /// <summary>بازسازی از دیتابیس بدون اعتبارسنجی دوباره. Domain fix 10: <c>internal</c> است تا فقط لایه EF و تست‌ها (InternalsVisibleTo) آن را صدا بزنند و لایه Application نتواند قواعد ساخت را دور بزند.</summary>
    internal static Email Reconstitute(string value) => new(value);

    public override string ToString() => Value;

    [GeneratedRegex(@"^[^@\s]+@[^@\s]+\.[^@\s]+$")]
    private static partial Regex Pattern();
}
