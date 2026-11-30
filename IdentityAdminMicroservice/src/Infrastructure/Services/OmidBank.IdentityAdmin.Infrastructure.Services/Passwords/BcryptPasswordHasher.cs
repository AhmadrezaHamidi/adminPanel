using OmidBank.IdentityAdmin.Core.Domain.PanelUsers;

namespace OmidBank.IdentityAdmin.Infrastructure.Services.Passwords;

/// <summary>
/// bcrypt with work factor 12 (pentest WSTG-CRYP-03). Old SHA hashes from the previous Identity are not verified
/// here: the helper that made them lives in OmidBank.Common's private feed. Such users get a reset password
/// (<c>PanelUser.ResetPassword</c>) or the old check is added in <see cref="VerifyLegacy"/>.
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
            return hash is not null && !string.IsNullOrEmpty(password) && VerifyLegacy(password, hash);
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

    /// <summary>The previous Identity's SHA check goes here when it is moved over; until then old hashes never match.</summary>
    private static bool VerifyLegacy(string password, PasswordHash hash) => false;
}
