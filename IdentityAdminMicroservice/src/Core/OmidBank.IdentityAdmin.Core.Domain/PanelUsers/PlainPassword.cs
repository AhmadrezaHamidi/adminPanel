using OmidBank.IdentityAdmin.Core.Domain.PanelUsers.Exceptions;

namespace OmidBank.IdentityAdmin.Core.Domain.PanelUsers;

/// <summary>A new password before hashing: 8 to 64 characters with a letter and a digit. Never stored or logged.</summary>
public sealed class PlainPassword
{
    public const int MinLength = 8;
    public const int MaxLength = 64;

    private PlainPassword(string value)
    {
        Value = value;
    }

    public string Value { get; }

    public static PlainPassword Of(string? value)
    {
        if (value is null || value.Length is < MinLength or > MaxLength
            || !value.Any(char.IsLetter) || !value.Any(char.IsDigit))
            throw new PasswordWeakException();

        return new PlainPassword(value);
    }

    /// <summary>A password that already passed a login, kept as it is when only its hash is upgraded.</summary>
    internal static PlainPassword Existing(string value) => new(value);

    public override string ToString() => "***";
}
