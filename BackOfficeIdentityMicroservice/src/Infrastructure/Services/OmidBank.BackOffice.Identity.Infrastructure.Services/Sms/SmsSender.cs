using System.Net.Http.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.Authentication.Abstractions;
using OmidBank.BackOffice.Identity.Infrastructure.Services.Sms.Options;

namespace OmidBank.BackOffice.Identity.Infrastructure.Services.Sms;

/// <summary>Sends the login code and the temporary password. The code and the full number are never logged. Development uses MockSmsSender instead.</summary>
public sealed class SmsSender(
    IHttpClientFactory httpClientFactory,
    IOptions<SmsOptions> options,
    ILogger<SmsSender> logger) : ISmsSender
{
    public Task<bool> SendLoginCodeAsync(string mobile, string code, CancellationToken ct) =>
        SendAsync(mobile, string.Format(options.Value.LoginTemplate, code), ct);

    public Task<bool> SendTemporaryPasswordAsync(string mobile, string password, CancellationToken ct) =>
        SendAsync(mobile, string.Format(options.Value.TemporaryPasswordTemplate, password), ct);

    public Task<bool> SendNoticeAsync(string mobile, string message, CancellationToken ct) =>
        SendAsync(mobile, message, ct);

    private async Task<bool> SendAsync(string mobile, string message, CancellationToken ct)
    {
        try
        {
            var client = httpClientFactory.CreateClient(SmsOptions.HttpClientName);
            using var request = new HttpRequestMessage(HttpMethod.Post, options.Value.SendPath.TrimStart('/'))
            {
                Content = JsonContent.Create(new
                {
                    mobile,
                    message
                })
            };
            if (!string.IsNullOrEmpty(options.Value.ApiKey))
                request.Headers.Add("X-Api-Key", options.Value.ApiKey);

            using var response = await client.SendAsync(request, ct);
            if (response.IsSuccessStatusCode)
                return true;

            logger.LogWarning("SMS provider answered {StatusCode} for {Mobile}", (int)response.StatusCode, Mask(mobile));
            return false;
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or InvalidOperationException)
        {
            logger.LogWarning(ex, "SMS provider did not answer for {Mobile}", Mask(mobile));
            return false;
        }
    }

    private static string Mask(string mobile) => mobile.Length > 4 ? $"***{mobile[^4..]}" : "***";
}
