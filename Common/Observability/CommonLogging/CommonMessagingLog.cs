// نسخهٔ اصلی از بستهٔ OmidBank.Common 0.0.14-order.1 (AdminPanelMicroservice/nupkgs قبلی)؛ کد تولیدشدهٔ LoggerMessage به همان اعلان‌های [LoggerMessage] برگردانده شد.
using Microsoft.Extensions.Logging;

namespace OmidBank.Common.Observability.CommonLogging;

public static partial class CommonMessagingLog
{
    [LoggerMessage(EventId = 4001, Level = LogLevel.Information, Message = "Message published {Topic} key={Key} size={SizeBytes}B")]
    public static partial void MessagePublished(ILogger logger, string topic, string key, int sizeBytes);

    [LoggerMessage(EventId = 4002, Level = LogLevel.Information, Message = "Message consumed {Topic} key={Key} in {ElapsedMs}ms")]
    public static partial void MessageConsumed(ILogger logger, string topic, string key, long elapsedMs);

    [LoggerMessage(EventId = 4003, Level = LogLevel.Error, Message = "Message handling failed {Topic} key={Key}")]
    public static partial void MessageFailed(ILogger logger, string topic, string key, Exception exception);

    [LoggerMessage(EventId = 4010, Level = LogLevel.Warning, Message = "Message routed to {Topic} key={Key} attempt={Attempt} route={Route}")]
    public static partial void MessageRetryWithDlq(ILogger logger, string topic, string key, int attempt, string route);
}
