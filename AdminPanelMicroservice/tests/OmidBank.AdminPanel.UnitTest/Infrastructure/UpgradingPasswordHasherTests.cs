using System.Security.Cryptography;
using OmidBank.AdminPanel.Core.Domain.PanelUsers;
using OmidBank.AdminPanel.Infrastructure.Services.Passwords;

namespace OmidBank.AdminPanel.UnitTest.Infrastructure;

/// <summary>Adapter: bcrypt for new hashes, the old Identity's PBKDF2 check for old ones, then an upgrade to bcrypt.</summary>
public class UpgradingPasswordHasherTests
{
    private readonly UpgradingPasswordHasher _hasher = new(new BcryptPasswordHasher(), new Pbkdf2LegacyPasswordVerifier());

    [Fact]
    public void a_new_hash_is_bcrypt_and_needs_no_rehash()
    {
        var hash = _hasher.Hash(PlainPassword.Of("Secret123"));

        hash.IsBcrypt.Should().BeTrue();
        _hasher.Verify("Secret123", hash).Should().BeTrue();
        _hasher.Verify("Secret124", hash).Should().BeFalse();
        _hasher.NeedsRehash(hash).Should().BeFalse();
    }

    [Fact]
    public void an_old_hash_verifies_its_password_and_needs_a_rehash()
    {
        var hash = PasswordHash.Of(LegacyHash("Secret123"));

        _hasher.Verify("Secret123", hash).Should().BeTrue();
        _hasher.Verify("Secret124", hash).Should().BeFalse();
        _hasher.NeedsRehash(hash).Should().BeTrue();
    }

    [Theory]
    [InlineData("5E884898DA28047151D0E56F8DC6292773603D0D6AABBDD62A11EF721D1542D8")]
    [InlineData("abc.not-base64.xyz")]
    [InlineData("99999999.AAAA.AAAA")]
    public void an_old_hash_in_an_unknown_format_never_matches(string stored)
    {
        _hasher.Verify("Secret123", PasswordHash.Of(stored)).Should().BeFalse();
    }

    [Fact]
    public void an_unknown_user_or_empty_password_never_matches()
    {
        _hasher.Verify("Secret123", null).Should().BeFalse();
        _hasher.Verify(null, PasswordHash.Of(LegacyHash("Secret123"))).Should().BeFalse();
    }

    [Fact]
    public void the_bcrypt_hasher_alone_never_accepts_an_old_hash()
    {
        new BcryptPasswordHasher().Verify("Secret123", PasswordHash.Of(LegacyHash("Secret123"))).Should().BeFalse();
    }

    private static string LegacyHash(string password)
    {
        const int iterations = 10_000;
        var salt = RandomNumberGenerator.GetBytes(16);
        var hash = Rfc2898DeriveBytes.Pbkdf2(password, salt, iterations, HashAlgorithmName.SHA256, 32);
        return $"{iterations}.{Convert.ToBase64String(salt)}.{Convert.ToBase64String(hash)}";
    }
}
