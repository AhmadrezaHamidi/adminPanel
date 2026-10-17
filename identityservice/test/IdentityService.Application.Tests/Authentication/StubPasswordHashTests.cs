using OmidBank.Common.Helper.Hashing;

namespace IdentityService.Application.Tests.Authentication;

/// <summary>Stub توسعهٔ OmidBank.Common: رمز دیگر برگشت‌پذیر («H:»+رمز) ذخیره نمی‌شود؛ PBKDF2 با نمک تصادفی.</summary>
public class StubPasswordHashTests
{
    [Fact]
    public void Hash_is_salted_pbkdf2_and_never_contains_the_password()
    {
        var a = Cryptography.Hash("Aa@12345");
        var b = Cryptography.Hash("Aa@12345");

        Assert.StartsWith("PBKDF2$", a);
        Assert.DoesNotContain("Aa@12345", a);
        Assert.NotEqual(a, b);               // نمک تصادفی
        Assert.False(Cryptography.IsLegacy(a));
    }

    [Fact]
    public void Verify_accepts_the_right_password_and_rejects_everything_else()
    {
        var hash = Cryptography.Hash("Aa@12345");

        Assert.True(Cryptography.Verify("Aa@12345", hash));
        Assert.False(Cryptography.Verify("Aa@12346", hash));
        Assert.False(Cryptography.Verify("", hash));
        Assert.False(Cryptography.Verify("Aa@12345", "PBKDF2$100000$not-base64$!!"));
        Assert.False(Cryptography.Verify("Aa@12345", "garbage"));
        Assert.False(Cryptography.Verify("Aa@12345", null!));
    }

    [Fact]
    public void Legacy_hash_still_verifies_so_existing_dev_users_can_log_in_until_upgraded()
    {
        Assert.True(Cryptography.IsLegacy("H:admin"));
        Assert.True(Cryptography.Verify("admin", "H:admin"));
        Assert.False(Cryptography.Verify("other", "H:admin"));

        // ارتقا: متن خوانا برداشته و دوباره هش می‌شود؛ رمز همان می‌ماند
        var upgraded = Cryptography.Hash(Cryptography.LegacyPlain("H:admin"));
        Assert.True(Cryptography.Verify("admin", upgraded));
    }
}
