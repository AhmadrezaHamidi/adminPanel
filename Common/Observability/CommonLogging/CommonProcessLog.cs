// نسخهٔ اصلی از بستهٔ OmidBank.Common 0.0.14-order.1 (AdminPanelMicroservice/nupkgs قبلی)؛ کد تولیدشدهٔ LoggerMessage به همان اعلان‌های [LoggerMessage] برگردانده شد.
using Microsoft.Extensions.Logging;

namespace OmidBank.Common.Observability.CommonLogging;

public static partial class CommonProcessLog
{
    [LoggerMessage(EventId = 9001, Level = LogLevel.Information, Message = "Process started {ProcessName}")]
    public static partial void ProcessStarted(ILogger logger, string processName);

    [LoggerMessage(EventId = 9002, Level = LogLevel.Information, Message = "Process completed {ProcessName} {Id} in {ElapsedMs}ms")]
    public static partial void ProcessCompleted(ILogger logger, string processName, string id, double elapsedMs);

    [LoggerMessage(EventId = 9003, Level = LogLevel.Information, Message = "Process completed {ProcessName} in {ElapsedMs}ms")]
    public static partial void ProcessCompleted(ILogger logger, string processName, double elapsedMs);

    [LoggerMessage(EventId = 9004, Level = LogLevel.Error, Message = "process filed {ProcessName} {id}")]
    public static partial void ProcessFailed(ILogger logger, string processName, string id, Exception exception);

    [LoggerMessage(EventId = 9005, Level = LogLevel.Error, Message = "{ProcessName} process failed")]
    public static partial void ProcessFailed(ILogger logger, string processName, Exception exception);
}
