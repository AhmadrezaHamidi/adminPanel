using OmidBank.BackOffice.Identity.Core.Domain.PanelUsers;

namespace OmidBank.BackOffice.Identity.Infrastructure.Services.Passwords;

/// <summary>
/// bcrypt with work factor 12 (pentest WSTG-CRYP-03). Only bcrypt hashes verify: an old SHA hash from the previous
/// Identity never matches, so its user needs an admin password reset (<c>PanelUser.ResetPassword</c>).
/// </summary>
public sealed class BcryptPasswordHasher : IPasswordHasher
{
    public const int WorkFactor = 12;

    /// <summary>Checked when there is no usable hash, so an unknown user name takes as long as a known one.</summary>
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
}
