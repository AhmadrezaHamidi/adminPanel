using Microsoft.Extensions.Logging;
using OmidBank.AdminPanel.Core.Contracts.Services.SecurityEvents.Abstractions;
using OmidBank.AdminPanel.Core.Domain.SecurityEvents;

namespace OmidBank.AdminPanel.Infrastructure.Services.SecurityEvents;

/// <summary>Adapter: writes the event to the log (Serilog → Elastic). Never throws.</summary>
public sealed class LogSecurityEventSink(ILogger<LogSecurityEventSink> logger) : ISecurityEventSink
{
    public Task WriteAsync(SecurityEvent securityEvent, CancellationToken ct)
    {
        logger.LogInformation(
            "SecurityEvent {Type} Success={Success} User={PanelUserId} UserName={UserName} Actor={ActorUserId} Ip={Ip} Path={Path} Reason={Reason}",
            securityEvent.Type, securityEvent.Success, securityEvent.PanelUserId, securityEvent.UserName,
            securityEvent.ActorUserId, securityEvent.IpAddress, securityEvent.Path, securityEvent.Reason);
        return Task.CompletedTask;
    }
}
