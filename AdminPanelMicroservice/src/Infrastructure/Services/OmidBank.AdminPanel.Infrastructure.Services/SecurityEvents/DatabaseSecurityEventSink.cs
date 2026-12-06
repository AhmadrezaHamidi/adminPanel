using OmidBank.AdminPanel.Core.Contracts.DAL.SecurityEvents;
using OmidBank.AdminPanel.Core.Contracts.Services.SecurityEvents.Abstractions;
using OmidBank.AdminPanel.Core.Domain.SecurityEvents;

namespace OmidBank.AdminPanel.Infrastructure.Services.SecurityEvents;

/// <summary>
/// Adapter: adds the event to the append-only table in the current unit of work; the caller's <c>SaveChanges</c>
/// stores it with the change it describes.
/// </summary>
public sealed class DatabaseSecurityEventSink(ISecurityEventsCommandRepository repository) : ISecurityEventSink
{
    public Task WriteAsync(SecurityEvent securityEvent, CancellationToken ct) => repository.InsertAsync(securityEvent, ct);
}
