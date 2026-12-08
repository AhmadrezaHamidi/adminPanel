using Microsoft.Extensions.Configuration;

namespace OmidBank.BackOffice.Identity.Infrastructure.EfSqlServer.Persistence;

public class SqlServerExecutionStrategyOptions
{
    public const string SectionName = "ExecutionStrategy";

    /// <summary>QA RES-03: 2 retries with 5 s connects stay well under Kong's 30 s (was 6 retries, up to 30 s apart).</summary>
    public int MaxRetryCount { get; set; } = 2;

    public int MaxRetryDelaySeconds { get; set; } = 2;

    public List<int> ErrorNumbersToAdd { get; set; } = [];

    public static SqlServerExecutionStrategyOptions From(IConfiguration configuration) =>
        configuration.GetSection(SectionName).Get<SqlServerExecutionStrategyOptions>() ?? new();
}
