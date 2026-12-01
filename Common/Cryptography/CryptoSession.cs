namespace OmidBank.Common.Cryptography;

public class CryptoSession<T>
{
    public string Key { get; set; } = string.Empty;
    public T Value { get; set; } = default!;
}
