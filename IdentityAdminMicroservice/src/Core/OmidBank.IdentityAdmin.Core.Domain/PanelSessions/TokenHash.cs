using System.Security.Cryptography;
using System.Text;
using OmidBank.IdentityAdmin.Core.Domain.PanelSessions.Exceptions;

namespace OmidBank.IdentityAdmin.Core.Domain.PanelSessions;

/// <summary>SHA-256 of the access token. The raw token is never stored, so a database leak gives no live session.</summary>
public sealed record TokenHash
{
    public const int Length = 64;

    private TokenHash(string value)
    {
        Value = value;
    }

    public string Value { get; }

    public static TokenHash Of(string? token)
    {
        if (string.IsNullOrWhiteSpace(token))
            throw new TokenRequiredException();

        return new TokenHash(Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token.Trim()))));
    }

    public static TokenHash Reconstitute(string value) => new(value);

    public override string ToString() => Value;
}
