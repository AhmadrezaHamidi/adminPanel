using OmidBank.AdminPanel.Core.Domain.PanelUsers;

namespace OmidBank.AdminPanel.Infrastructure.Services.Passwords;

/// <summary>
/// bcrypt with work factor 12 (pentest WSTG-CRYP-03). Knows bcrypt only: a non-bcrypt hash never matches here.
/// Old hashes from the previous Identity are handled by <see cref="UpgradingPasswordHasher"/>, which wraps this class.
/// </summary>
public sealed class BcryptPasswordHasher : IPasswordHasher
{
    public const int WorkFactor = 12;

    /// <summary>Checked when the user does not exist, so an unknown user name takes as long as a known one.</summary>
    private static readonly string DummyHash = BCrypt.Net.BCrypt.HashPassword("not-a-real-password-1", WorkFactor);

    public PasswordHash Hash(PlainPassword password) =>
        PasswordHash.Of(BCrypt.Net.BCrypt.HashPassword(password.Value, WorkFactor));

    public bool Verify(string? password, PasswordHash? hash)
    {
        if (hash is null || !hash.IsBcrypt)
        {
            BCrypt.Net.BCrypt.Verify(password ?? string.Empty, DummyHash);
            return false;
        }

        if (string.IsNullOrEmpty(password))
            return false;

        try
        {
            return BCrypt.Net.BCrypt.Verify(password, hash.Value);
        }
        catch (BCrypt.Net.SaltParseException)
        {
            return false;
        }
    }

    public bool NeedsRehash(PasswordHash hash) =>
        !hash.IsBcrypt || BCrypt.Net.BCrypt.PasswordNeedsRehash(hash.Value, WorkFactor);
}
