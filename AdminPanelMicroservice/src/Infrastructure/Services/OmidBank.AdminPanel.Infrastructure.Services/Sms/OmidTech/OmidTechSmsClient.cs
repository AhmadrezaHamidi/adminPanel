using System.Net.Http.Json;
using Microsoft.Extensions.Options;
using OmidBank.AdminPanel.Infrastructure.Services.Sms.Options;

namespace OmidBank.AdminPanel.Infrastructure.Services.Sms.OmidTech;

/// <summary>
/// Adaptee: OmidTech's SMS API with its own request and answer, and no idea of the login port.
/// Only this class knows the path, the body field names and the API key header. To use the bank's own client
/// (SendActivationCodeFromThirdPartyOmidTech → ResponseSendSms), change this class only; the adapter stays.
/// </summary>
public sealed class OmidTechSmsClient(IHttpClientFactory httpClientFactory, IOptions<SmsOptions> options)
{
    /// <summary>Throws <see cref="HttpRequestException"/> or <see cref="TaskCanceledException"/> when OmidTech does not answer.</summary>
    public async Task<ResponseSendSms> SendAsync(string mobile, string message, CancellationToken ct)
    {
        var client = httpClientFactory.CreateClient(SmsOptions.HttpClientName);
        using var request = new HttpRequestMessage(HttpMethod.Post, options.Value.SendPath.TrimStart('/'))
        {
            Content = JsonContent.Create(new { mobile, message })
        };
        if (!string.IsNullOrEmpty(options.Value.ApiKey))
            request.Headers.Add("X-Api-Key", options.Value.ApiKey);

        using var response = await client.SendAsync(request, ct);
        return new ResponseSendSms(response.IsSuccessStatusCode, (int)response.StatusCode);
    }
}

/// <summary>OmidTech's answer, named like the bank's client so the two can be swapped.</summary>
public sealed record ResponseSendSms(bool IsSuccess, int StatusCode);
