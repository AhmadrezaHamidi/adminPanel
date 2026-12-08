using OmidBank.BackOffice.Identity.Core.Contracts.Services.PanelUsers.Enums;

namespace OmidBank.BackOffice.Identity.Core.Contracts.Services.PanelUsers.Abstractions;

/// <summary>Shahkar: does this mobile number belong to this national code? Adapter in Infrastructure.Services.</summary>
public interface IIdentityVerifier
{
    Task<EIdentityMatch> MatchAsync(string mobile, string nationalCode, CancellationToken ct);
}
