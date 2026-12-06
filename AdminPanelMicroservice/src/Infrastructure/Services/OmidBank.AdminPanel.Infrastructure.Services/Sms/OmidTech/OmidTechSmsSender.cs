using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using OmidBank.AdminPanel.Core.Contracts.Services.Authentication.Abstractions;
using OmidBank.AdminPanel.Infrastructure.Services.Sms.Options;

namespace OmidBank.AdminPanel.Infrastructure.Services.Sms.OmidTech;

/// <summary>
/// Adapter: <see cref="ISmsSender"/> (what the login needs) over <see cref="OmidTechSmsClient"/> (what OmidTech offers).
/// It builds the text from the template, turns OmidTech's answer and errors into <c>true</c>/<c>false</c>,
/// and never logs the code or the full number.
/// </summary>
public sealed class OmidTechSmsSender(
    OmidTechSmsClient client,
    IOptions<SmsOptions> options,
    ILogger<OmidTechSmsSender> logger) : ISmsSender
{
    public async Task<bool> SendLoginCodeAsync(string mobile, string code, CancellationToken ct)
    {
        try
        {
            var response = await client.SendAsync(mobile, string.Format(options.Value.LoginTemplate, code), ct);
            if (response.IsSuccess)
                return true;

            logger.LogWarning("SMS provider answered {StatusCode} for {Mobile}", response.StatusCode, Mask(mobile));
            return false;
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            logger.LogWarning(ex, "SMS provider did not answer for {Mobile}", Mask(mobile));
            return false;
        }
    }

    private static string Mask(string mobile) => mobile.Length > 4 ? $"***{mobile[^4..]}" : "***";
}
