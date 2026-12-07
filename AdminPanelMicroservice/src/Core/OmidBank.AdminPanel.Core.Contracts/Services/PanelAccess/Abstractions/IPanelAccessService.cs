using OmidBank.Common.Models.Read.Results;
using OmidBank.AdminPanel.Core.Contracts.Services.PanelAccess.Response;

namespace OmidBank.AdminPanel.Core.Contracts.Services.PanelAccess.Abstractions;

/// <summary>Session id → who, which permission keys, which data scope. Used by this service's filter and by Facility (Resolve).</summary>
public interface IPanelAccessService
{
    Task<Result<PanelAccessResponse>> Resolve(string? sessionId, string? userAgent, CancellationToken ct);
}
