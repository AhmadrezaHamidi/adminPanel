// نسخهٔ اصلی از بستهٔ OmidBank.Common 0.0.14-order.1 (AdminPanelMicroservice/nupkgs قبلی)؛ کد تولیدشدهٔ LoggerMessage به همان اعلان‌های [LoggerMessage] برگردانده شد.
using Microsoft.Extensions.Logging;

namespace OmidBank.Common.Observability.CommonLogging;

public static partial class CommonCacheLog
{
    [LoggerMessage(EventId = 6001, Level = LogLevel.Information, Message = "Cache hit {CacheName} key={Key}")]
    public static partial void CacheHit(ILogger logger, string cacheName, string key);

    [LoggerMessage(EventId = 6002, Level = LogLevel.Information, Message = "Cache miss {CacheName} key={Key}")]
    public static partial void CacheMiss(ILogger logger, string cacheName, string key);

    [LoggerMessage(EventId = 6003, Level = LogLevel.Warning, Message = "Cache set failed {CacheName} key={Key}")]
    public static partial void CacheSetFailed(ILogger logger, string cacheName, string key, Exception exception);
}
