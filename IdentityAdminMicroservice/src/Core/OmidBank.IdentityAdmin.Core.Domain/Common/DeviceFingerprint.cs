using System.Security.Cryptography;
using System.Text;
using OmidBank.IdentityAdmin.Core.Domain.Common.Exceptions;

namespace OmidBank.IdentityAdmin.Core.Domain.Common;

/// <summary>
/// Pentest WSTG-SESS-07: a session and a login challenge belong to the device that started them. The device is the
/// SHA-256 of its User-Agent (Facility forwards the browser's one in <c>X-Client-User-Agent</c>).
/// </summary>
public sealed record DeviceFingerprint
{
    public const int Length = 64;

    private DeviceFingerprint(string value)
    {
        Value = value;
    }

    public string Value { get; }

    public static DeviceFingerprint FromUserAgent(string? userAgent) =>
        new(Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(userAgent ?? string.Empty))));

    public static DeviceFingerprint Reconstitute(string value)
    {
        if (string.IsNullOrEmpty(value) || value.Length != Length)
            throw new DeviceFingerprintInvalidException();

        return new DeviceFingerprint(value);
    }

    public override string ToString() => Value;
}
