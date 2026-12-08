namespace OmidBank.BackOffice.Identity.Core.Domain.PanelUsers;

/// <summary>
/// هش ذخیره‌شده رمز؛ فقط bcrypt پذیرفته می‌شود (پنتست WSTG-CRYP-03). هش قدیمی SHA هرگز تأیید نمی‌شود
/// و کاربرش باید رمز را با ریست ادمین عوض کند. <see cref="ToString"/> عمداً <c>***</c> است تا هش در لاگ نیاید.
/// </summary>
public sealed record PasswordHash
{
    public const int MaxLength = 100;

    private PasswordHash(string value)
    {
        Value = value;
    }

    public string Value { get; }

    /// <summary>هش‌های bcrypt با <c>$2</c> شروع می‌شوند (<c>$2a$</c>، <c>$2b$</c>، ...).</summary>
    public bool IsBcrypt => Value.StartsWith("$2", StringComparison.Ordinal);

    /// <summary>هش خالی یا بلندتر از <see cref="MaxLength"/> پذیرفته نمی‌شود.</summary>
    public static PasswordHash Of(string value)
    {
        if (string.IsNullOrWhiteSpace(value) || value.Length > MaxLength)
            throw new ArgumentException("A password hash is required.", nameof(value));

        return new PasswordHash(value);
    }

    public override string ToString() => "***";
}
