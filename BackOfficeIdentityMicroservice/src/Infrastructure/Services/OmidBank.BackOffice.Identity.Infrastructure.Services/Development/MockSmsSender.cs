using Microsoft.Extensions.Logging;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.Authentication.Abstractions;

namespace OmidBank.BackOffice.Identity.Infrastructure.Services.Development;

/// <summary>Development: the SMS is not sent; only a log line with the last 4 digits of the number.</summary>
public sealed class MockSmsSender(ILogger<MockSmsSender> logger) : ISmsSender
{
    public Task<bool> SendLoginCodeAsync(string mobile, string code, CancellationToken ct)
    {
        logger.LogInformation("[mock] login SMS not sent to {Mobile}; Development code is {Code}",
            mobile.Length > 4 ? $"***{mobile[^4..]}" : "***", DevelopmentMocks.OtpCode);
        return Task.FromResult(true);
    }

    public Task<bool> SendNoticeAsync(string mobile, string message, CancellationToken ct)
    {
        logger.LogInformation("[mock] notice SMS not sent to {Mobile}: {Message}",
            mobile.Length > 4 ? $"***{mobile[^4..]}" : "***", message);
        return Task.FromResult(true);
    }
}
