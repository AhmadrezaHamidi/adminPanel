using Microsoft.Extensions.Logging;
using OmidBank.AdminPanel.Core.Contracts.Services.PanelUsers.Abstractions;
using OmidBank.AdminPanel.Core.Contracts.Services.PanelUsers.Enums;
using OmidBank.AdminPanel.Infrastructure.Services.Shahkar.Provider;

namespace OmidBank.AdminPanel.Infrastructure.Services.Shahkar;

/// <summary>
/// Adapter: <see cref="IIdentityVerifier"/> over <see cref="ShahkarClient"/>. Does the mobile number belong to the
/// national code? Any failure is <see cref="EIdentityMatch.Unavailable"/>.
/// </summary>
public sealed class ShahkarIdentityVerifier(
    ShahkarClient client,
    ILogger<ShahkarIdentityVerifier> logger) : IIdentityVerifier
{
    public async Task<EIdentityMatch> MatchAsync(string mobile, string nationalCode, CancellationToken ct)
    {
        try
        {
            var body = await client.MatchAsync(mobile, nationalCode, ct);
            return body is null ? EIdentityMatch.Unavailable
                : body.IsMatched ? EIdentityMatch.Matched : EIdentityMatch.NotMatched;
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or System.Text.Json.JsonException)
        {
            logger.LogWarning(ex, "Shahkar did not answer");
            return EIdentityMatch.Unavailable;
        }
    }
}
