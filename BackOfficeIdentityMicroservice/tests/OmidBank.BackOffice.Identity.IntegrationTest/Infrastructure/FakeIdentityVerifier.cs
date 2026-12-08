using OmidBank.BackOffice.Identity.Core.Contracts.Services.PanelUsers.Abstractions;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.PanelUsers.Enums;

namespace OmidBank.BackOffice.Identity.IntegrationTest.Infrastructure;

/// <summary>Shahkar stand-in: every pair matches, except the mobile numbers a test marks.</summary>
public sealed class FakeIdentityVerifier : IIdentityVerifier
{
    private readonly Dictionary<string, EIdentityMatch> _answers = new();

    public void Answer(string mobile, EIdentityMatch match)
    {
        lock (_answers)
            _answers[mobile] = match;
    }

    public Task<EIdentityMatch> MatchAsync(string mobile, string nationalCode, CancellationToken ct)
    {
        lock (_answers)
            return Task.FromResult(_answers.GetValueOrDefault(mobile, EIdentityMatch.Matched));
    }
}
