using Microsoft.Extensions.Logging;
using OmidBank.Common.Data.Abstraction;
using OmidBank.AdminPanel.Core.Contracts.Services.Common.Abstractions;
using OmidBank.AdminPanel.Core.Contracts.Services.SecurityEvents.Abstractions;
using OmidBank.AdminPanel.Core.Domain.SecurityEvents;

namespace OmidBank.AdminPanel.Core.ApplicationService.Services.SecurityEvents;

/// <summary>
/// Builds the event and hands it to every <see cref="ISecurityEventSink"/> adapter (log, then the append-only table),
/// so an event survives a database outage in one of the two. <see cref="WriteNowAsync"/> never throws into the business flow.
/// </summary>
public sealed class SecurityEventLog(
    IEnumerable<ISecurityEventSink> sinks,
    IRequestContext requestContext,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider,
    ILogger<SecurityEventLog> logger) : ISecurityEventLog
{
    public async Task AddAsync(
        ESecurityEventType type,
        bool success,
        Guid? panelUserId,
        string? userName,
        string? reason,
        CancellationToken ct)
    {
        var securityEvent = Create(type, success, panelUserId, userName, reason);
        foreach (var sink in sinks)
            await sink.WriteAsync(securityEvent, ct);
    }

    public async Task WriteNowAsync(
        ESecurityEventType type,
        bool success,
        Guid? panelUserId,
        string? userName,
        string? reason,
        CancellationToken ct)
    {
        try
        {
            await AddAsync(type, success, panelUserId, userName, reason, ct);
            await unitOfWork.SaveChangesAsync(ct);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            logger.LogError(exception, "Security event {Type} was not stored", type);
        }
    }

    private SecurityEvent Create(ESecurityEventType type, bool success, Guid? panelUserId, string? userName, string? reason)
    {
        var context = new SecurityEventContext(
            requestContext.IpAddress,
            requestContext.UserAgent,
            requestContext.Path,
            requestContext.CurrentUserId);
        return SecurityEvent.Record(
            type, success, panelUserId, userName, reason, context, timeProvider.GetLocalNow().DateTime);
    }
}
