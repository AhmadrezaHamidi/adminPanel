using OmidBank.AdminPanel.Core.Domain.SecurityEvents;

namespace OmidBank.AdminPanel.Core.Contracts.DAL.SecurityEvents;

/// <summary>Append-only (pentest LOG-03): insert, nothing else.</summary>
public interface ISecurityEventsCommandRepository
{
    Task InsertAsync(SecurityEvent securityEvent, CancellationToken ct = default);
}
