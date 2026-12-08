using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Options;

namespace OmidBank.BackOffice.Identity.Client;

/// <summary>
/// HttpClient نوع‌دار برای BackOfficeIdentity. Retry، Timeout و Circuit Breaker را AddStandardResilienceHandler می‌دهد؛
/// این متد GET است و تکرارش بی‌خطر است.
/// </summary>
public sealed class BackOfficeIdentityAccessClient(HttpClient http, IOptions<BackOfficeIdentityAuthOptions> options)
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() } // BackOfficeIdentity عدد می‌فرستد؛ این هر دو را می‌پذیرد.
    };

    /// <returns>دسترسی، یا <see cref="CachedAccess.Denied"/> وقتی BackOfficeIdentity نشست را رد کرد (401/403/404).</returns>
    /// <exception cref="BackOfficeIdentityUnavailableException">BackOfficeIdentity جواب درست نداد.</exception>
    public async Task<CachedAccess> ResolveAsync(string sessionId, string clientUserAgent, string? correlationId,
        CancellationToken ct)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, options.Value.AccessPath);
        // همان کوکی مرورگر را جلو می‌بریم؛ HttpClient کوکی خودش را نگه نمی‌دارد (UseCookies=false در ServiceCollectionExtensions).
        request.Headers.TryAddWithoutValidation("Cookie", $"{options.Value.CookieName}={sessionId}");
        request.Headers.TryAddWithoutValidation(IncomingSession.ClientUserAgentHeader, clientUserAgent);
        if (!string.IsNullOrEmpty(correlationId))
            request.Headers.TryAddWithoutValidation(IncomingSession.CorrelationHeader, correlationId);

        HttpResponseMessage response;
        try
        {
            response = await http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, ct);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException
                                       or Polly.CircuitBreaker.BrokenCircuitException
                                       or Polly.Timeout.TimeoutRejectedException && !ct.IsCancellationRequested)
        {
            throw new BackOfficeIdentityUnavailableException("BackOfficeIdentity did not answer.", ex);
        }

        using (response)
        {
            if (response.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden or HttpStatusCode.NotFound)
                return CachedAccess.Denied;

            if (!response.IsSuccessStatusCode)
                throw new BackOfficeIdentityUnavailableException($"BackOfficeIdentity answered {(int)response.StatusCode}.");

            var envelope = await response.Content.ReadFromJsonAsync<Envelope>(Json, ct);
            return envelope is { IsSuccess: true, Data: { } data } ? new CachedAccess(data) : CachedAccess.Denied;
        }
    }

    /// <summary>پاکت Result&lt;T&gt; در OmidBank.Common.</summary>
    private sealed record Envelope(bool IsSuccess, PanelAccess? Data);
}
