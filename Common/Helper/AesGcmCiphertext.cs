namespace OmidBank.Common.Helper;

public class AesGcmCiphertext
{
    public byte[] Nonce { get; }
    public byte[] Tag { get; }
    public byte[] CiphertextBytes { get; }

    public static AesGcmCiphertext FromBase64String(string data)
    {
        var dataBytes = Convert.FromBase64String(data);
        return new AesGcmCiphertext(
            dataBytes.Take(System.Security.Cryptography.AesGcm.NonceByteSizes.MaxSize).ToArray(),
            dataBytes[^System.Security.Cryptography.AesGcm.TagByteSizes.MaxSize..],
            dataBytes[System.Security.Cryptography.AesGcm.NonceByteSizes.MaxSize..^System.Security.Cryptography.AesGcm.TagByteSizes.MaxSize]
        );
    }

    public AesGcmCiphertext(byte[] nonce, byte[] tag, byte[] ciphertextBytes)
    {
        Nonce = nonce;
        Tag = tag;
        CiphertextBytes = ciphertextBytes;
    }

    public override string ToString()
    {
        return Convert.ToBase64String(Nonce.Concat(CiphertextBytes).Concat(Tag).ToArray());
    }
}
