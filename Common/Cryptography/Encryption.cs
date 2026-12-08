using System.Security.Cryptography;
using System.Text;
using Newtonsoft.Json;
using Newtonsoft.Json.Serialization;
using OmidBank.Common.Cryptography.Abstraction;
using OmidBank.Common.Helper;
using OmidBank.Common.Requests;

namespace OmidBank.Common.Cryptography;

public class Encryption : IEncryption
{
    private const int GcmMobileMinVersion = 107;
    private const int GcmPwaMinVersion = 101;

    private static readonly JsonSerializerSettings CamelCase = new()
    {
        ContractResolver = new CamelCasePropertyNamesContractResolver(),
        DateParseHandling = DateParseHandling.None
    };

    private static readonly Lazy<string> PrivateKeyPem = new(() =>
        File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "pemFile", "PrivateKey.pem")));

    private static readonly Lazy<string> ThirdPartyPrivateKeyPem = new(() =>
        File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "pemFile", "PrivateKeyThirdparty.pem")));

    public string Encrypt(string jsonDataModel, string keyAES, RequestInfo? clientInfo, string? encryptRequestData)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(encryptRequestData);
        return EncryptGcm(jsonDataModel, keyAES, encryptRequestData);
    }

    public CryptoSession<T> Decrypt<T>(string encryptedData, string encryptedKey, RequestInfo? clientInfo = null) =>
        DecryptGcm<T>(encryptedData, encryptedKey, DecryptRsa);

    public string EncryptIPG(string jsonDataModel, string keyAES, string? version, string? encryptRequestData)
    {
        if (string.IsNullOrEmpty(version))
            return Convert.ToBase64String(EncryptCbc(Encoding.UTF8.GetBytes(jsonDataModel), Convert.FromBase64String(keyAES)));

        ArgumentException.ThrowIfNullOrWhiteSpace(encryptRequestData);
        return EncryptGcm(jsonDataModel, keyAES, encryptRequestData);
    }

    public CryptoSession<T> DecryptIPG<T>(string encryptedData, string encryptedKey, string? version)
    {
        if (!string.IsNullOrEmpty(version))
            return DecryptGcm<T>(encryptedData, encryptedKey, DecryptRsa);

        var decryptKey = DecryptRsa(encryptedKey);
        var json = Encoding.UTF8.GetString(DecryptCbc(Convert.FromBase64String(encryptedData), Convert.FromBase64String(decryptKey)));
        return CreateSession<T>(decryptKey, json);
    }

    public string DecryptAES(string encryptedData, string encryptedKey, RequestInfo? clientInfo)
    {
        var key = Convert.FromBase64String(encryptedKey);
        if (UseGcm(clientInfo))
            return DecryptGcmToString(encryptedData, key);

        return Encoding.UTF8.GetString(DecryptCbc(Convert.FromBase64String(encryptedData), key));
    }

    public string AesGcmEncryption(string jsonDataModel, string keyAES, string encryptRequestData) =>
        EncryptGcm(jsonDataModel, keyAES, encryptRequestData);

    public CryptoSession<T> AesGcmDecryption<T>(string encryptedData, string encryptedKey) =>
        DecryptGcm<T>(encryptedData, encryptedKey, DecryptRsa);

    public CryptoSession<T> AesGcmDecryptionThirdParties<T>(string encryptedData, string encryptedKey) =>
        DecryptGcm<T>(encryptedData, encryptedKey, DecryptRsaThirdParty);

    private static string EncryptGcm(string plaintext, string keyAesBase64, string nonceSourceBase64)
    {
        var plaintextBytes = Encoding.UTF8.GetBytes(plaintext);
        var key = Convert.FromBase64String(keyAesBase64);
        using var aes = new AesGcm(key, AesGcm.TagByteSizes.MaxSize);
        var envelope = AesGcmCiphertext.FromBase64String(nonceSourceBase64);
        var ciphertextBytes = new byte[plaintextBytes.Length];
        aes.Encrypt(envelope.Nonce, plaintextBytes, ciphertextBytes, envelope.Tag);
        return new AesGcmCiphertext(envelope.Nonce, envelope.Tag, ciphertextBytes).ToString();
    }

    private static CryptoSession<T> DecryptGcm<T>(string encryptedData, string encryptedKey, Func<string, string> decryptRsa)
    {
        var decryptKey = decryptRsa(encryptedKey);
        var json = DecryptGcmToString(encryptedData, Convert.FromBase64String(decryptKey));
        return CreateSession<T>(decryptKey, json);
    }

    private static string DecryptGcmToString(string encryptedData, byte[] key)
    {
        using var aes = new AesGcm(key, AesGcm.TagByteSizes.MaxSize);
        var envelope = AesGcmCiphertext.FromBase64String(encryptedData);
        var plaintextBytes = new byte[envelope.CiphertextBytes.Length];
        aes.Decrypt(envelope.Nonce, envelope.CiphertextBytes, envelope.Tag, plaintextBytes);
        return Encoding.UTF8.GetString(plaintextBytes);
    }

    private static CryptoSession<T> CreateSession<T>(string key, string json) =>
        new()
        {
            Key = key,
            Value = JsonConvert.DeserializeObject<T>(json, CamelCase)!
        };

    private static string DecryptRsa(string encryptedKey) =>
        DecryptRsaWithPem(PrivateKeyPem.Value, encryptedKey);

    private static string DecryptRsaThirdParty(string encryptedKey) =>
        DecryptRsaWithPem(ThirdPartyPrivateKeyPem.Value, encryptedKey);

    private static string DecryptRsaWithPem(string pem, string encryptedKey)
    {
        using var rsa = RSA.Create();
        rsa.ImportFromPem(pem);
        return Encoding.UTF8.GetString(rsa.Decrypt(Convert.FromBase64String(encryptedKey), RSAEncryptionPadding.Pkcs1));
    }

    private static bool UseGcm(RequestInfo? clientInfo)
    {
        if (clientInfo is null || string.IsNullOrEmpty(clientInfo.Version))
            return false;

        var parts = clientInfo.Version.Split('.');
        if (parts.Length < 2)
            return false;

        var currentVersion = int.Parse($"{int.Parse(parts[0]):d2}{int.Parse(parts[1]):d2}");
        return (clientInfo.AppId == AppEnum.MobileApp && currentVersion >= GcmMobileMinVersion)
            || (clientInfo.AppId == AppEnum.Pwa && currentVersion >= GcmPwaMinVersion);
    }

    private static byte[] EncryptCbc(byte[] plaintext, byte[] key)
    {
        using var aes = Aes.Create();
        aes.Key = key;
        aes.Mode = CipherMode.CBC;
        aes.Padding = PaddingMode.PKCS7;
        aes.IV = new byte[aes.BlockSize / 8];
        using var encryptor = aes.CreateEncryptor();
        return encryptor.TransformFinalBlock(plaintext, 0, plaintext.Length);
    }

    private static byte[] DecryptCbc(byte[] ciphertext, byte[] key)
    {
        using var aes = Aes.Create();
        aes.Key = key;
        aes.Mode = CipherMode.CBC;
        aes.Padding = PaddingMode.PKCS7;
        aes.IV = new byte[aes.BlockSize / 8];
        using var decryptor = aes.CreateDecryptor();
        return decryptor.TransformFinalBlock(ciphertext, 0, ciphertext.Length);
    }
}
