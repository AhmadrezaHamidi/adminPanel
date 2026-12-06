using OmidBank.AdminPanel.Core.Domain.SecurityEvents;

namespace OmidBank.AdminPanel.Core.Contracts.Services.SecurityEvents.Abstractions;

/// <summary>
/// Where a security event goes. <see cref="ISecurityEventLog"/> sends each event to every registered sink, in
/// registration order: the log first (never fails), then the database. Adapters live in Infrastructure.Services.
/// </summary>
public interface ISecurityEventSink
{
    Task WriteAsync(SecurityEvent securityEvent, CancellationToken ct);
}
