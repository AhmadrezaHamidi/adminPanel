using Microsoft.Extensions.Logging;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.PanelUsers.Abstractions;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.PanelUsers.Enums;

namespace OmidBank.BackOffice.Identity.Infrastructure.Services.Development;

/// <summary>Development: Shahkar is not called; every mobile matches its national code.</summary>
public sealed class MockIdentityVerifier(ILogger<MockIdentityVerifier> logger) : IIdentityVerifier
{
    public Task<EIdentityMatch> MatchAsync(string mobile, string nationalCode, CancellationToken ct)
    {
        logger.LogInformation("[mock] Shahkar not called; answering Matched");
        return Task.FromResult(EIdentityMatch.Matched);
    }
}
