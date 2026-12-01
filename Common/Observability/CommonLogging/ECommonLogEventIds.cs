// نسخهٔ اصلی از بستهٔ OmidBank.Common 0.0.14-order.1 (AdminPanelMicroservice/nupkgs قبلی)؛ کد تولیدشدهٔ LoggerMessage به همان اعلان‌های [LoggerMessage] برگردانده شد.
namespace OmidBank.Common.Observability.CommonLogging;

public enum ECommonLogEventIds
{
    InfrastructureAndStartup = 1000,
    HttpClientAndServer = 2000,
    Database = 3000,
    MessagingAndQueue = 4000,
    AuthNAndAuthZAndSecurity = 5000,
    CacheAndRateLimit = 6000,
    BackgroundJobsAndScheduling = 7000,
    AuditNoSampling = 8000,
    Process = 9000,
    BusinessMilestones = 10000
}
