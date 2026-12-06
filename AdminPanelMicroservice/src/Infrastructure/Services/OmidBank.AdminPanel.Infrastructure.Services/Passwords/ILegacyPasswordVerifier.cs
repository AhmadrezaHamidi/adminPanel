namespace OmidBank.AdminPanel.Infrastructure.Services.Passwords;

/// <summary>
/// Checks a password against a hash made by the previous Identity (not bcrypt). Verify only: new hashes are always bcrypt.
/// </summary>
public interface ILegacyPasswordVerifier
{
    bool Verify(string password, string legacyHash);
}
