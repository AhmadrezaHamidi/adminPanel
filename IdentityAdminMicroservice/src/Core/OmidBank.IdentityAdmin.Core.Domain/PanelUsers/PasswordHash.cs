namespace OmidBank.IdentityAdmin.Core.Domain.PanelUsers;

/// <summary>Stored password hash. New hashes are bcrypt (pentest WSTG-CRYP-03); old SHA hashes are upgraded at login.</summary>
public sealed record PasswordHash
{
    public const int MaxLength = 100;

    private PasswordHash(string value)
    {
        Value = value;
    }

    public string Value { get; }

    public bool IsBcrypt => Value.StartsWith("$2", StringComparison.Ordinal);

    public static PasswordHash Of(string value)
    {
        if (string.IsNullOrWhiteSpace(value) || value.Length > MaxLength)
            throw new ArgumentException("A password hash is required.", nameof(value));

        return new PasswordHash(value);
    }

    public override string ToString() => "***";
}
