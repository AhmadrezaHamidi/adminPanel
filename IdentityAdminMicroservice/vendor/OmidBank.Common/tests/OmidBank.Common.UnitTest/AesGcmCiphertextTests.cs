using FluentAssertions;
using OmidBank.Common.Helper;

namespace OmidBank.Common.UnitTest;

public sealed class AesGcmCiphertextTests
{
    [Fact]
    public void Roundtrip_preserves_bytes()
    {
        var nonce = new byte[12];
        var tag = new byte[16];
        var cipher = new byte[] { 1, 2, 3 };
        Random.Shared.NextBytes(nonce);
        Random.Shared.NextBytes(tag);

        var original = new AesGcmCiphertext(nonce, tag, cipher);
        var parsed = AesGcmCiphertext.FromBase64String(original.ToString());

        parsed.Nonce.Should().Equal(nonce);
        parsed.Tag.Should().Equal(tag);
        parsed.CiphertextBytes.Should().Equal(cipher);
    }
}
