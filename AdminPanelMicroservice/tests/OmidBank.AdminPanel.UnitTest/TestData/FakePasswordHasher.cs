using OmidBank.AdminPanel.Core.Domain.PanelUsers;

namespace OmidBank.AdminPanel.UnitTest.TestData;

/// <summary>Readable stand-in for bcrypt, so domain tests stay fast.</summary>
internal sealed class FakePasswordHasher : IPasswordHasher
{
    public PasswordHash Hash(PlainPassword password) => PasswordHash.Of("$2fake$" + password.Value);

    public bool Verify(string? password, PasswordHash? hash) =>
        !string.IsNullOrEmpty(password) && hash is not null && hash.Value == "$2fake$" + password;

    public bool NeedsRehash(PasswordHash hash) => !hash.IsBcrypt;
}
