namespace OmidBank.IdentityAdmin.Core.Domain.PanelUsers;

/// <summary>Domain port; bcrypt (cost 12) lives in Infrastructure.Services.</summary>
public interface IPasswordHasher
{
    PasswordHash Hash(PlainPassword password);

    /// <summary>
    /// <c>false</c> for an empty password. A missing hash still spends the time of a real check, so an unknown
    /// user name answers as slowly as a known one.
    /// </summary>
    bool Verify(string? password, PasswordHash? hash);

    /// <summary><c>true</c> for an old (non-bcrypt) hash that should be replaced after a successful login.</summary>
    bool NeedsRehash(PasswordHash hash);
}
