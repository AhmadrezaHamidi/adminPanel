// نسخهٔ اصلی از بستهٔ OmidBank.Common 0.0.14-order.1 (AdminPanelMicroservice/nupkgs قبلی)؛ کد تولیدشدهٔ LoggerMessage به همان اعلان‌های [LoggerMessage] برگردانده شد.
using Microsoft.Extensions.Logging;

namespace OmidBank.Common.Observability.CommonLogging;

public static partial class CommonJobLog
{
    [LoggerMessage(EventId = 7001, Level = LogLevel.Information, Message = "Job started {JobName} {JobId}")]
    public static partial void JobStarted(ILogger logger, string jobName, string jobId);

    [LoggerMessage(EventId = 7002, Level = LogLevel.Information, Message = "Job completed {JobName} {JobId} in {ElapsedMs}ms")]
    public static partial void JobCompleted(ILogger logger, string jobName, string jobId, long elapsedMs);

    [LoggerMessage(EventId = 7003, Level = LogLevel.Error, Message = "Job failed {JobName} {JobId}")]
    public static partial void JobFailed(ILogger logger, string jobName, string jobId, Exception exception);
}
