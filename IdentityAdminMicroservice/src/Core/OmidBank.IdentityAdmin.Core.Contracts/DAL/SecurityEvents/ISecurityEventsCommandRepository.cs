using OmidBank.IdentityAdmin.Core.Domain.SecurityEvents;

namespace OmidBank.IdentityAdmin.Core.Contracts.DAL.SecurityEvents;

/// <summary>Append-only (pentest LOG-03): insert, nothing else.</summary>
public interface ISecurityEventsCommandRepository
{
    Task InsertAsync(SecurityEvent securityEvent, CancellationToken ct = default);
}
