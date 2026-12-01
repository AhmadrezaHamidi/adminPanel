// نسخهٔ اصلی از بستهٔ OmidBank.Common 0.0.14-order.1 (AdminPanelMicroservice/nupkgs قبلی)؛ کد تولیدشدهٔ LoggerMessage به همان اعلان‌های [LoggerMessage] برگردانده شد.
using Microsoft.Extensions.Logging;

namespace OmidBank.Common.Observability.CommonLogging;

public static partial class CommonAuditLog
{
    [LoggerMessage(EventId = 8001, Level = LogLevel.Information, Message = "AUDIT {Action} by {ActorId} on {Resource} outcome={Outcome}")]
    public static partial void AuditEvent(ILogger logger, string action, string actorId, string resource, string outcome);
}
