using OmidBank.Common.Cryptography;
using OmidBank.Common.Requests;

namespace OmidBank.Common.Cryptography.Abstraction;

public interface IEncryption
{
    string Encrypt(string jsonDataModel, string keyAES, RequestInfo? clientInfo, string? encryptRequestData);
    CryptoSession<T> Decrypt<T>(string encryptedData, string encryptedKey, RequestInfo? clientInfo = null);
    string DecryptAES(string encryptedData, string encryptedKey, RequestInfo? clientInfo);
    string EncryptIPG(string jsonDataModel, string keyAES, string? version, string? encryptRequestData);
    CryptoSession<T> DecryptIPG<T>(string encryptedData, string encryptedKey, string? version);
    string AesGcmEncryption(string jsonDataModel, string keyAES, string encryptRequestData);
    CryptoSession<T> AesGcmDecryption<T>(string encryptedData, string encryptedKey);
    CryptoSession<T> AesGcmDecryptionThirdParties<T>(string encryptedData, string encryptedKey);
}
