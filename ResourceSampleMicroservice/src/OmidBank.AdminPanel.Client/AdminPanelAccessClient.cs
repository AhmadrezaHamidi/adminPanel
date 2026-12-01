using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Options;

namespace OmidBank.AdminPanel.Client;

/// <summary>
/// HttpClient نوع‌دار برای AdminPanel. Retry، Timeout و Circuit Breaker را AddStandardResilienceHandler می‌دهد؛
/// این متد GET است و تکرارش بی‌خطر است.
/// </summary>
public sealed class AdminPanelAccessClient(HttpClient http, IOptions<AdminPanelAuthOptions> options)
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() } // AdminPanel عدد می‌فرستد؛ این هر دو را می‌پذیرد.
    };

    /// <returns>دسترسی، یا <see cref="CachedAccess.Denied"/> وقتی AdminPanel توکن را رد کرد (401/403/404).</returns>
    /// <exception cref="AdminPanelUnavailableException">AdminPanel جواب درست نداد.</exception>
    public async Task<CachedAccess> ResolveAsync(string token, string clientUserAgent, string? correlationId,
        CancellationToken ct)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, options.Value.AccessPath);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        request.Headers.TryAddWithoutValidation(IncomingToken.ClientUserAgentHeader, clientUserAgent);
        if (!string.IsNullOrEmpty(correlationId))
            request.Headers.TryAddWithoutValidation(IncomingToken.CorrelationHeader, correlationId);

        HttpResponseMessage response;
        try
        {
            response = await http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, ct);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException
                                       or Polly.CircuitBreaker.BrokenCircuitException
                                       or Polly.Timeout.TimeoutRejectedException && !ct.IsCancellationRequested)
        {
            throw new AdminPanelUnavailableException("AdminPanel did not answer.", ex);
        }

        using (response)
        {
            if (response.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden or HttpStatusCode.NotFound)
                return CachedAccess.Denied;

            if (!response.IsSuccessStatusCode)
                throw new AdminPanelUnavailableException($"AdminPanel answered {(int)response.StatusCode}.");

            var envelope = await response.Content.ReadFromJsonAsync<Envelope>(Json, ct);
            return envelope is { IsSuccess: true, Data: { } data } ? new CachedAccess(data) : CachedAccess.Denied;
        }
    }

    /// <summary>پاکت Result&lt;T&gt; در OmidBank.Common.</summary>
    private sealed record Envelope(bool IsSuccess, PanelAccess? Data);
}
