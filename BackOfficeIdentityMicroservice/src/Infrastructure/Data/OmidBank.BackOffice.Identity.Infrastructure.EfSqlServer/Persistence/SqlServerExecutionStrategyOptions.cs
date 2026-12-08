using Microsoft.Extensions.Configuration;

namespace OmidBank.BackOffice.Identity.Infrastructure.EfSqlServer.Persistence;

public class SqlServerExecutionStrategyOptions
{
    public const string SectionName = "ExecutionStrategy";

    public int MaxRetryCount { get; set; } = 6;

    public int MaxRetryDelaySeconds { get; set; } = 30;

    public List<int> ErrorNumbersToAdd { get; set; } = [];

    public static SqlServerExecutionStrategyOptions From(IConfiguration configuration) =>
        configuration.GetSection(SectionName).Get<SqlServerExecutionStrategyOptions>() ?? new();
}
