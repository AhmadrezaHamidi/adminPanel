using OmidBank.IdentityAdmin.Core.Domain.PanelUsers;
using OmidBank.IdentityAdmin.Infrastructure.Services.Passwords;

namespace OmidBank.IdentityAdmin.UnitTest.Infrastructure;

public class BcryptPasswordHasherTests
{
    private readonly BcryptPasswordHasher _hasher = new();

    [Fact]
    public void a_bcrypt_hash_verifies_only_its_password()
    {
        var hash = _hasher.Hash(PlainPassword.Of("Secret123"));

        hash.IsBcrypt.Should().BeTrue();
        _hasher.Verify("Secret123", hash).Should().BeTrue();
        _hasher.Verify("Secret124", hash).Should().BeFalse();
        _hasher.NeedsRehash(hash).Should().BeFalse();
    }

    [Fact]
    public void an_unknown_user_or_empty_password_never_matches()
    {
        _hasher.Verify("Secret123", null).Should().BeFalse();
        _hasher.Verify(null, _hasher.Hash(PlainPassword.Of("Secret123"))).Should().BeFalse();
    }

    [Fact]
    public void an_old_sha_hash_needs_a_rehash()
    {
        _hasher.NeedsRehash(PasswordHash.Of("5E884898DA28047151D0E56F8DC6292773603D0D6AABBDD62A11EF721D1542D8"))
            .Should().BeTrue();
    }
}
