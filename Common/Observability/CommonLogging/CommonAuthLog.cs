// نسخهٔ اصلی از بستهٔ OmidBank.Common 0.0.14-order.1 (AdminPanelMicroservice/nupkgs قبلی)؛ کد تولیدشدهٔ LoggerMessage به همان اعلان‌های [LoggerMessage] برگردانده شد.
using Microsoft.Extensions.Logging;

namespace OmidBank.Common.Observability.CommonLogging;

public static partial class CommonAuthLog
{
    [LoggerMessage(EventId = 5001, Level = LogLevel.Information, Message = "Auth success for {UserId} via {AuthScheme}")]
    public static partial void AuthSuccess(ILogger logger, string userId, string authScheme);

    [LoggerMessage(EventId = 5002, Level = LogLevel.Warning, Message = "Auth failed for {UserIdHint} via {AuthScheme}")]
    public static partial void AuthFailed(ILogger logger, string userIdHint, string authScheme, Exception exception);

    [LoggerMessage(EventId = 5101, Level = LogLevel.Warning, Message = "Access denied for {UserId} on {Resource} ({Reason})")]
    public static partial void AuthorizationDenied(ILogger logger, string userId, string resource, string reason);
}
