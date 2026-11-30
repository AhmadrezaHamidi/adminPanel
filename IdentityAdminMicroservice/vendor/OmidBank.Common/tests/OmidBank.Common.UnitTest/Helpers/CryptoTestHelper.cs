using System.Security.Cryptography;
using System.Text;
using OmidBank.Common.Helper;

namespace OmidBank.Common.UnitTest.Helpers;

internal static class CryptoTestHelper
{
    public static string ReadPrivateKeyPem() =>
        File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "pemFile", "PrivateKey.pem"));

    public static string ReadThirdPartyPrivateKeyPem() =>
        File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "pemFile", "PrivateKeyThirdparty.pem"));

    public static string RandomAesKeyBase64()
    {
        var key = new byte[32];
        RandomNumberGenerator.Fill(key);
        return Convert.ToBase64String(key);
    }

    public static string CreateNonceEnvelopeBase64()
    {
        var nonce = new byte[AesGcm.NonceByteSizes.MaxSize];
        RandomNumberGenerator.Fill(nonce);
        var tag = new byte[AesGcm.TagByteSizes.MaxSize];
        RandomNumberGenerator.Fill(tag);
        return new AesGcmCiphertext(nonce, tag, []).ToString();
    }

    public static string RsaEncryptWithPrivateKeyPem(string privateKeyPem, string plaintext)
    {
        using var rsa = RSA.Create();
        rsa.ImportFromPem(privateKeyPem);
        var encrypted = rsa.Encrypt(Encoding.UTF8.GetBytes(plaintext), RSAEncryptionPadding.Pkcs1);
        return Convert.ToBase64String(encrypted);
    }
}
