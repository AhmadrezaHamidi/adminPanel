using OmidBank.BackOffice.Identity.Core.Domain.PanelUsers.Exceptions;

namespace OmidBank.BackOffice.Identity.Core.Domain.PanelUsers;

/// <summary>
/// رمز جدید پیش از هش شدن. قاعده: ۸ تا ۶۴ کاراکتر، دست‌کم یک حرف و یک رقم.
/// هرگز ذخیره یا لاگ نمی‌شود و <see cref="ToString"/> فقط <c>***</c> برمی‌گرداند.
/// </summary>
public sealed class PlainPassword
{
    public const int MinLength = 8;
    public const int MaxLength = 64;

    private PlainPassword(string value)
    {
        Value = value;
    }

    public string Value { get; }

    /// <summary>اعتبارسنجی رمز جدید؛ رمز ضعیف <see cref="PasswordWeakException"/> می‌دهد.</summary>
    public static PlainPassword Of(string? value)
    {
        if (value is null || value.Length is < MinLength or > MaxLength
            || !value.Any(char.IsLetter) || !value.Any(char.IsDigit))
            throw new PasswordWeakException();

        return new PlainPassword(value);
    }

    public override string ToString() => "***";
}
