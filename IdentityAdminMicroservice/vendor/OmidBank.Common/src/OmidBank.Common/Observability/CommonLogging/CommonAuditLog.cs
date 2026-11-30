// Company.Logging/CommonAuditLog.cs

using Microsoft.Extensions.Logging;

namespace OmidBank.Common.Observability.CommonLogging;

public static partial class CommonAuditLog
{
    // Keep in a separate sink/stream with longer retention, no sampling
    [LoggerMessage(EventId = 8001, Level = LogLevel.Information,
        Message = "AUDIT {Action} by {ActorId} on {Resource} outcome={Outcome}")]
    public static partial void AuditEvent(ILogger logger, string action, string actorId, string resource, string outcome);
}