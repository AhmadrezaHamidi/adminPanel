using System.Net.Http.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.PanelUsers.Abstractions;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.PanelUsers.Enums;
using OmidBank.BackOffice.Identity.Infrastructure.Services.Shahkar.Options;

namespace OmidBank.BackOffice.Identity.Infrastructure.Services.Shahkar;

/// <summary>Does the mobile number belong to the national code? Any failure is <see cref="EIdentityMatch.Unavailable"/>.</summary>
public sealed class ShahkarIdentityVerifier(
    IHttpClientFactory httpClientFactory,
    IOptions<ShahkarOptions> options,
    ILogger<ShahkarIdentityVerifier> logger) : IIdentityVerifier
{
    public async Task<EIdentityMatch> MatchAsync(string mobile, string nationalCode, CancellationToken ct)
    {
        try
        {
            var client = httpClientFactory.CreateClient(ShahkarOptions.HttpClientName);
            using var request = new HttpRequestMessage(HttpMethod.Post, options.Value.MatchPath.TrimStart('/'))
            {
                Content = JsonContent.Create(new { mobile, nationalCode })
            };
            if (!string.IsNullOrEmpty(options.Value.ApiKey))
                request.Headers.Add("X-Api-Key", options.Value.ApiKey);

            using var response = await client.SendAsync(request, ct);
            if (!response.IsSuccessStatusCode)
            {
                logger.LogWarning("Shahkar answered {StatusCode}", (int)response.StatusCode);
                return EIdentityMatch.Unavailable;
            }

            var body = await response.Content.ReadFromJsonAsync<ShahkarMatchResponse>(ct);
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
