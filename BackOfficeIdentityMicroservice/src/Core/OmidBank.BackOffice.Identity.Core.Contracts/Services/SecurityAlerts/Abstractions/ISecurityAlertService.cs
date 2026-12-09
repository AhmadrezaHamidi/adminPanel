namespace OmidBank.BackOffice.Identity.Core.Contracts.Services.SecurityAlerts.Abstractions;

public interface ISecurityAlertService
{
    /// <summary>Evaluates every rule; returns the number of new alerts raised.</summary>
    Task<int> EvaluateAsync(CancellationToken ct);
}
