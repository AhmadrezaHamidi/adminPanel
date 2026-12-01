// نسخهٔ اصلی از بستهٔ OmidBank.Common 0.0.14-order.1 (AdminPanelMicroservice/nupkgs قبلی)؛ کد تولیدشدهٔ LoggerMessage به همان اعلان‌های [LoggerMessage] برگردانده شد.
using Microsoft.Extensions.Logging;

namespace OmidBank.Common.Observability.CommonLogging;

public static partial class CommonInfrastructureLog
{
    [LoggerMessage(EventId = 1001, Level = LogLevel.Information, Message = "Service starting {Service} v{Version}")]
    public static partial void ServiceStarting(ILogger logger, string service, string version);

    [LoggerMessage(EventId = 1002, Level = LogLevel.Information, Message = "Service started {Service}")]
    public static partial void ServiceStarted(ILogger logger, string service);

    [LoggerMessage(EventId = 1003, Level = LogLevel.Warning, Message = "Health degraded {CheckName} {Reason}")]
    public static partial void HealthDegraded(ILogger logger, string checkName, string reason);

    [LoggerMessage(EventId = 1004, Level = LogLevel.Error, Message = "Uncaught exception")]
    public static partial void UnhandledException(ILogger logger, Exception exception);
}
