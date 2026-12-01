// نسخهٔ اصلی از بستهٔ OmidBank.Common 0.0.14-order.1 (AdminPanelMicroservice/nupkgs قبلی)؛ کد تولیدشدهٔ LoggerMessage به همان اعلان‌های [LoggerMessage] برگردانده شد.
using Microsoft.Extensions.Logging;

namespace OmidBank.Common.Observability.CommonLogging;

public static partial class CommonDatabaseLog
{
    [LoggerMessage(EventId = 3001, Level = LogLevel.Information, Message = "DB query {DbOp} {Table} in {ElapsedMs}ms")]
    public static partial void DbQuery(ILogger logger, string dbOp, string table, long elapsedMs);

    [LoggerMessage(EventId = 3002, Level = LogLevel.Warning, Message = "Slow DB query {DbOp} {Table} in {ElapsedMs}ms (threshold {ThresholdMs}ms)")]
    public static partial void DbSlowQuery(ILogger logger, string dbOp, string table, long elapsedMs, long thresholdMs);

    [LoggerMessage(EventId = 3003, Level = LogLevel.Error, Message = "DB failure {DbOp} {Table}")]
    public static partial void DbFailure(ILogger logger, string dbOp, string table, Exception exception);

    [LoggerMessage(EventId = 3010, Level = LogLevel.Information, Message = "DB migration applied {MigrationId}")]
    public static partial void DbMigrationApplied(ILogger logger, string migrationId);
}
