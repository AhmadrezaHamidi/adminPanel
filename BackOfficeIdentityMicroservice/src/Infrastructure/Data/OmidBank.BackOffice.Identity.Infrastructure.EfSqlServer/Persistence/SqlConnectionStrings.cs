using Microsoft.Data.SqlClient;

namespace OmidBank.BackOffice.Identity.Infrastructure.EfSqlServer.Persistence;

/// <summary>
/// QA RES-01/RES-03: with SQL Server down, the default 15 s connect timeout times six retries kept a request open past
/// Kong's 30 s (504) and /health/ready took 14.6 s. A connection string that sets no timeout gets
/// <see cref="DefaultConnectTimeoutSeconds"/>; one that sets it (Connect Timeout=...) is left as it is.
/// </summary>
public static class SqlConnectionStrings
{
    public const int DefaultConnectTimeoutSeconds = 5;

    public static string WithConnectTimeout(string connectionString)
    {
        if (string.IsNullOrWhiteSpace(connectionString))
            return connectionString;

        var builder = new SqlConnectionStringBuilder(connectionString);
        var given = connectionString.Contains("Connect Timeout", StringComparison.OrdinalIgnoreCase)
                    || connectionString.Contains("Connection Timeout", StringComparison.OrdinalIgnoreCase);
        if (!given)
            builder.ConnectTimeout = DefaultConnectTimeoutSeconds;
        return builder.ConnectionString;
    }
}
