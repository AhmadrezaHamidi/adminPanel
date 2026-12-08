using OmidBank.BackOffice.Identity.Core.Domain.SecurityEvents;

namespace OmidBank.BackOffice.Identity.Core.Contracts.Services.SecurityEvents.Abstractions;

/// <summary>
/// Adds a security event to the current unit of work, with the request's IP, User-Agent, path and admin.
/// The caller's <c>SaveChanges</c> stores it with the change it describes; <see cref="WriteNowAsync"/> is for
/// events with no other change (a 401 from the middleware).
/// </summary>
public interface ISecurityEventLog
{
    Task AddAsync(ESecurityEventType type, bool success, Guid? panelUserId, string? userName, string? reason, CancellationToken ct);

    Task WriteNowAsync(ESecurityEventType type, bool success, Guid? panelUserId, string? userName, string? reason, CancellationToken ct);
}
