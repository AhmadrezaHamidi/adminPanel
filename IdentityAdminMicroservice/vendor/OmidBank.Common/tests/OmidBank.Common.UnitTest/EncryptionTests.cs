using FluentAssertions;
using OmidBank.Common.Cryptography;
using OmidBank.Common.Requests;
using OmidBank.Common.UnitTest.Helpers;

namespace OmidBank.Common.UnitTest;

public sealed class EncryptionTests
{
    private readonly Encryption _sut = new();

    [Fact]
    public void AesGcm_roundtrip_with_rsa_key()
    {
        var aesKey = CryptoTestHelper.RandomAesKeyBase64();
        var envelope = CryptoTestHelper.CreateNonceEnvelopeBase64();
        var json = "{\"name\":\"test\"}";

        var encrypted = _sut.AesGcmEncryption(json, aesKey, envelope);
        var rsaEncryptedKey = CryptoTestHelper.RsaEncryptWithPrivateKeyPem(CryptoTestHelper.ReadPrivateKeyPem(), aesKey);

        var session = _sut.AesGcmDecryption<Dictionary<string, string>>(encrypted, rsaEncryptedKey);
        session.Key.Should().Be(aesKey);
        session.Value["name"].Should().Be("test");
    }

    [Fact]
    public void Third_party_rsa_decrypt_path_works()
    {
        var aesKey = CryptoTestHelper.RandomAesKeyBase64();
        var envelope = CryptoTestHelper.CreateNonceEnvelopeBase64();
        var encrypted = _sut.Encrypt("{\"x\":1}", aesKey, null, envelope);
        var rsaKey = CryptoTestHelper.RsaEncryptWithPrivateKeyPem(CryptoTestHelper.ReadThirdPartyPrivateKeyPem(), aesKey);
        var session = _sut.AesGcmDecryptionThirdParties<Dictionary<string, int>>(encrypted, rsaKey);
        session.Value["x"].Should().Be(1);
    }

    [Fact]
    public void EncryptIPG_and_DecryptIPG_support_legacy_and_gcm()
    {
        var aesKey = CryptoTestHelper.RandomAesKeyBase64();
        var keyBytes = Convert.FromBase64String(aesKey);
        var legacyCipher = _sut.EncryptIPG("{\"msg\":\"hello\"}", aesKey, version: null, encryptRequestData: null);
        var rsaKey = CryptoTestHelper.RsaEncryptWithPrivateKeyPem(CryptoTestHelper.ReadPrivateKeyPem(), aesKey);
        var legacy = _sut.DecryptIPG<Dictionary<string, string>>(legacyCipher, rsaKey, version: null);
        legacy.Value["msg"].Should().Be("hello");

        var envelope = CryptoTestHelper.CreateNonceEnvelopeBase64();
        var gcmCipher = _sut.EncryptIPG("{\"a\":1}", aesKey, "1", envelope);
        var gcm = _sut.DecryptIPG<Dictionary<string, int>>(gcmCipher, rsaKey, "1");
        gcm.Value["a"].Should().Be(1);
    }

    [Fact]
    public void DecryptAES_uses_cbc_or_gcm_based_on_client_version()
    {
        var aesKey = CryptoTestHelper.RandomAesKeyBase64();
        var legacy = _sut.EncryptIPG("plain", aesKey, null, null);
        _sut.DecryptAES(legacy, aesKey, null).Should().Be("plain");

        var envelope = CryptoTestHelper.CreateNonceEnvelopeBase64();
        var gcmPayload = _sut.AesGcmEncryption("gcm-text", aesKey, envelope);
        var client = new RequestInfo { AppId = AppEnum.MobileApp, Version = "2.0" };
        _sut.DecryptAES(gcmPayload, aesKey, client).Should().Be("gcm-text");
    }

    [Fact]
    public void Encrypt_throws_when_request_data_missing()
    {
        var act = () => _sut.Encrypt("{}", CryptoTestHelper.RandomAesKeyBase64(), null, null);
        act.Should().Throw<ArgumentException>();
    }
}
