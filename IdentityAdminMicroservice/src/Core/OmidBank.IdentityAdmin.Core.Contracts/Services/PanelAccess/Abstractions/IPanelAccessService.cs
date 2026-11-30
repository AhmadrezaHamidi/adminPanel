using OmidBank.Common.Models.Read.Results;
using OmidBank.IdentityAdmin.Core.Contracts.Services.PanelAccess.Response;

namespace OmidBank.IdentityAdmin.Core.Contracts.Services.PanelAccess.Abstractions;

/// <summary>Token → who, which permission keys, which data scope. Used by this service's filter and by Facility (Resolve).</summary>
public interface IPanelAccessService
{
    Task<Result<PanelAccessResponse>> Resolve(string? token, string? userAgent, CancellationToken ct);
}
