using System.Buffers.Text;
using System.Security.Cryptography;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.Authentication.Abstractions;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.Authentication.Models;

namespace OmidBank.BackOffice.Identity.Infrastructure.Services.Sessions;

/// <summary>
/// 256 random bits (CSPRNG), Base64Url: 43 characters. Carries nothing (no user, no expiry, no signature key to leak);
/// the database row found by its hash is the session.
/// </summary>
public sealed class RandomSessionIdIssuer : ISessionIdIssuer
{
    public const int Bytes = 32;
    public const int Length = 43;

    public IssuedSession Issue(TimeSpan lifetime, DateTime now) =>
        new(Base64Url.EncodeToString(RandomNumberGenerator.GetBytes(Bytes)), now.Add(lifetime));

    public bool IsWellFormed(string? sessionId) =>
        sessionId is { Length: Length } && sessionId.All(c => char.IsAsciiLetterOrDigit(c) || c is '-' or '_');
}
