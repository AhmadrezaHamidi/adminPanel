namespace IdentityService.Application.Common;

public interface IPasswordHasher
{
    string Hash(string password);
    bool Verify(string password, string hash);
}

/// <summary>همان الگوریتم LoginHandler فعلی (OmidBank.Common.Helper.Hashing.Cryptography).</summary>
public sealed class PasswordHasher : IPasswordHasher
{
    // ⚠ نام متد هش‌کردن را با کتابخانهٔ OmidBank تطبیق بده (Verify در LoginHandler فعلی استفاده شده).
    public string Hash(string password) => OmidBank.Common.Helper.Hashing.Cryptography.Hash(password);

    public bool Verify(string password, string hash) => OmidBank.Common.Helper.Hashing.Cryptography.Verify(password, hash);
}
