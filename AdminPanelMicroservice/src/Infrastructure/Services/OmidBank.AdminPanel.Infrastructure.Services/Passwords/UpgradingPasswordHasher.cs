using OmidBank.AdminPanel.Core.Domain.PanelUsers;

namespace OmidBank.AdminPanel.Infrastructure.Services.Passwords;

/// <summary>
/// The <see cref="IPasswordHasher"/> the app uses: bcrypt for every new hash and every bcrypt check, the old Identity's
/// check (<see cref="ILegacyPasswordVerifier"/>) for an old hash. <see cref="NeedsRehash"/> is <c>true</c> for an old
/// hash, so <c>PanelUser.UpgradePasswordHash</c> replaces it with bcrypt after the first successful login.
/// </summary>
public sealed class UpgradingPasswordHasher(BcryptPasswordHasher bcrypt, ILegacyPasswordVerifier legacy) : IPasswordHasher
{
    public PasswordHash Hash(PlainPassword password) => bcrypt.Hash(password);

    public bool Verify(string? password, PasswordHash? hash)
    {
        if (hash is null || hash.IsBcrypt)
            return bcrypt.Verify(password, hash);

        // bcrypt's dummy check first, so an old hash takes at least as long as a bcrypt one.
        bcrypt.Verify(password, null);
        return !string.IsNullOrEmpty(password) && legacy.Verify(password, hash.Value);
    }

    public bool NeedsRehash(PasswordHash hash) => bcrypt.NeedsRehash(hash);
}
