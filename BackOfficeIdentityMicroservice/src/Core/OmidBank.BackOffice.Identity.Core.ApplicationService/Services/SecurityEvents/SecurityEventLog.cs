using Microsoft.Extensions.Logging;
using OmidBank.Common.Data.Abstraction;
using OmidBank.BackOffice.Identity.Core.Contracts.DAL.SecurityEvents;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.Common.Abstractions;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.SecurityEvents.Abstractions;
using OmidBank.BackOffice.Identity.Core.Domain.SecurityEvents;

namespace OmidBank.BackOffice.Identity.Core.ApplicationService.Services.SecurityEvents;

/// <summary>
/// Writes to the append-only table and to the log (Serilog → Elastic), so an event survives a database outage
/// in one of the two. Never throws into the business flow.
/// </summary>
public sealed class SecurityEventLog(
    ISecurityEventsCommandRepository repository,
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
        await repository.InsertAsync(securityEvent, ct);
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
        var securityEvent = SecurityEvent.Record(
            type, success, panelUserId, userName, reason, context, timeProvider.GetLocalNow().DateTime);

        logger.LogInformation(
            "SecurityEvent {Type} Success={Success} User={PanelUserId} UserName={UserName} Actor={ActorUserId} Ip={Ip} Path={Path} Reason={Reason}",
            securityEvent.Type, securityEvent.Success, securityEvent.PanelUserId, securityEvent.UserName,
            securityEvent.ActorUserId, securityEvent.IpAddress, securityEvent.Path, securityEvent.Reason);

        return securityEvent;
    }
}
