using System.Security.Cryptography;
using System.Text;
using OmidBank.AdminPanel.Core.Domain.Common.Exceptions;

namespace OmidBank.AdminPanel.Core.Domain.Common;

/// <summary>
/// Pentest WSTG-SESS-07: a session and a login challenge belong to the device that started them. The device is the
/// SHA-256 of its User-Agent (Facility forwards the browser's one in <c>X-Client-User-Agent</c>).
/// <para>
/// Domain fix 11 (kept on purpose): a User-Agent is public and easy to copy, so this is not proof of the device. It
/// only stops a stolen token from working as-is in another browser. The real secret stays the token (HttpOnly
/// cookie, stored only as <see cref="PanelSessions.TokenHash"/>). Adding the IP is left out because mobile and
/// office networks change it during a session; a stronger binding (a device cookie or a key pair) needs Facility
/// and the frontend to send it too, so it is a separate change, not a domain one.
/// </para>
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

    internal static DeviceFingerprint Reconstitute(string value)
    {
        if (string.IsNullOrEmpty(value) || value.Length != Length)
            throw new DeviceFingerprintInvalidException();

        return new DeviceFingerprint(value);
    }

    public override string ToString() => Value;
}
