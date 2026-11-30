using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using OmidBank.Common.Observability.CommonLogging;

namespace OmidBank.Common.UnitTest;

public sealed class CommonLoggingTests
{
    private readonly ILogger _logger = NullLogger.Instance;

    [Fact]
    public void Common_logs_emit_without_throwing()
    {
        CommonAuditLog.AuditEvent(_logger, "a", "actor", "res", "ok");
        CommonAuthLog.AuthSuccess(_logger, "u", "scheme");
        CommonAuthLog.AuthFailed(_logger, "hint", "scheme", new Exception("x"));
        CommonAuthLog.AuthorizationDenied(_logger, "u", "res", "reason");
        CommonCacheLog.CacheHit(_logger, "c", "k");
        CommonCacheLog.CacheMiss(_logger, "c", "k");
        CommonCacheLog.CacheSetFailed(_logger, "c", "k", new Exception("x"));
        CommonDatabaseLog.DbQuery(_logger, "select", "t", 1);
        CommonDatabaseLog.DbSlowQuery(_logger, "select", "t", 100, 50);
        CommonDatabaseLog.DbFailure(_logger, "insert", "t", new Exception("x"));
        CommonDatabaseLog.DbMigrationApplied(_logger, "m1");
        CommonGrpcLog.GrpcInUnary(_logger, "m", 0, 1);
        CommonGrpcLog.GrpcInSlow(_logger, "m", 0, 100, 50);
        CommonGrpcLog.GrpcInFailure(_logger, "m", new Exception("x"));
        CommonGrpcLog.GrpcInStreamStart(_logger, "m");
        CommonGrpcLog.GrpcInStreamEnd(_logger, "m", 0, 1, 2);
        CommonGrpcLog.GrpcInCancelled(_logger, "m");
        CommonGrpcLog.GrpcInDeadlineExceeded(_logger, "m");
        CommonGrpcLog.GrpcOutUnary(_logger, "m", 0, 1);
        CommonGrpcLog.GrpcOutSlow(_logger, "m", 0, 100, 50);
        CommonGrpcLog.GrpcOutFailure(_logger, "m", new Exception("x"));
        CommonGrpcLog.GrpcOutStreamStart(_logger, "m");
        CommonGrpcLog.GrpcOutStreamEnd(_logger, "m", 0, 1, 2);
        CommonGrpcLog.GrpcOutCancelled(_logger, "m");
        CommonGrpcLog.GrpcOutDeadlineExceeded(_logger, "m");
        CommonGrpcLog.GrpcNonOkStatus(_logger, "m", 13, "detail");
        CommonGrpcLog.GrpcMetadataSizes(_logger, 1, 2, "m");
        CommonGrpcLog.GrpcRetry(_logger, "m", 1, "reason");
        CommonGrpcLog.GrpcInRequestHeaders(_logger, "m", new { h = 1 });
        CommonGrpcLog.GrpcInRequestBody(_logger, "m", new { b = 1 });
        CommonGrpcLog.GrpcInResponseHeaders(_logger, "m", 0, new { h = 1 });
        CommonGrpcLog.GrpcInResponseBody(_logger, "m", 0, new { b = 1 });
        CommonHttpLog.HttpOutSummary(_logger, "GET", "host", "/p", 200, 1);
        CommonHttpLog.HttpOutSlow(_logger, "GET", "host", "/p", 200, 100, 50);
        CommonHttpLog.HttpOutFailure(_logger, "GET", "host", "/p", 0, 1, new Exception("x"));
        CommonHttpLog.HttpOutRequestHeaders(_logger, "GET", "host", "/p", new { h = 1 });
        CommonHttpLog.HttpOutRequestBody(_logger, "GET", "host", "/p", new { b = 1 });
        CommonHttpLog.HttpOutResponseHeaders(_logger, "GET", "host", "/p", 200, new { h = 1 });
        CommonHttpLog.HttpOutResponseBody(_logger, "GET", "host", "/p", 200, new { b = 1 });
        CommonHttpLog.HttpInSummary(_logger, "GET", "/r", 200, 1);
        CommonHttpLog.HttpInSlow(_logger, "GET", "host", "/p", 200, 100, 50);
        CommonHttpLog.HttpInFailure(_logger, "GET", "host", "/p", "type", 500, new Exception("x"));
        CommonHttpLog.HttpInRequestHeaders(_logger, "GET", "/r", new { h = 1 });
        CommonHttpLog.HttpInRequestBody(_logger, "GET", "/r", new { b = 1 });
        CommonHttpLog.HttpInResponseHeaders(_logger, "GET", "/r", 200, new { h = 1 });
        CommonHttpLog.HttpInResponseBody(_logger, "GET", "/r", 200, new { b = 1 });
        CommonInfrastructureLog.ServiceStarting(_logger, "s", "1");
        CommonInfrastructureLog.ServiceStarted(_logger, "s");
        CommonInfrastructureLog.HealthDegraded(_logger, "c", "r");
        CommonInfrastructureLog.UnhandledException(_logger, new Exception("x"));
        CommonJobLog.JobStarted(_logger, "j", "id");
        CommonJobLog.JobCompleted(_logger, "j", "id", 1);
        CommonJobLog.JobFailed(_logger, "j", "id", new Exception("x"));
        CommonMessagingLog.MessagePublished(_logger, "t", "k", 1);
        CommonMessagingLog.MessageConsumed(_logger, "t", "k", 1);
        CommonMessagingLog.MessageFailed(_logger, "t", "k", new Exception("x"));
        CommonMessagingLog.MessageRetryWithDlq(_logger, "t", "k", 1, "dlq");
        CommonProcessLog.ProcessStarted(_logger, "p");
        CommonProcessLog.ProcessCompleted(_logger, "p", "id", 1);
        CommonProcessLog.ProcessCompleted(_logger, "p", 1);
        CommonProcessLog.ProcessFailed(_logger, "p", "id", new Exception("x"));
        CommonProcessLog.ProcessFailed(_logger, "p", new Exception("x"));
    }
}
