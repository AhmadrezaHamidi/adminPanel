using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace OmidBank.BackOffice.Identity.Infrastructure.EfSqlServer.Persistence;

public sealed class SqlServerDatabaseExecutionStrategy(
    ExecutionStrategyDependencies dependencies,
    SqlServerExecutionStrategyOptions options)
    : SqlServerRetryingExecutionStrategy(
        dependencies,
        options.MaxRetryCount,
        TimeSpan.FromSeconds(options.MaxRetryDelaySeconds),
        options.ErrorNumbersToAdd is { Count: > 0 } ? options.ErrorNumbersToAdd : null)
{
}
