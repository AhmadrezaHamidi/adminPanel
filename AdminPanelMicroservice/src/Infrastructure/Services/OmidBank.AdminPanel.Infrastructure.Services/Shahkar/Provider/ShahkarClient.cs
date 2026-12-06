using System.Net.Http.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using OmidBank.AdminPanel.Infrastructure.Services.Shahkar.Options;

namespace OmidBank.AdminPanel.Infrastructure.Services.Shahkar.Provider;

/// <summary>
/// Adaptee: the Shahkar API with its own request and answer. Only this class knows the path, the body and the
/// API key header. To use the bank's ShahkarServiceProvider.ValidateIdentityByShahkar instead, change this class only.
/// </summary>
public sealed class ShahkarClient(
    IHttpClientFactory httpClientFactory,
    IOptions<ShahkarOptions> options,
    ILogger<ShahkarClient> logger)
{
    /// <summary><c>null</c> when Shahkar answered with an error status or an empty body.</summary>
    public async Task<ShahkarMatchResponse?> MatchAsync(string mobile, string nationalCode, CancellationToken ct)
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
            return null;
        }

        return await response.Content.ReadFromJsonAsync<ShahkarMatchResponse>(ct);
    }
}

public sealed record ShahkarMatchResponse(bool IsMatched);
