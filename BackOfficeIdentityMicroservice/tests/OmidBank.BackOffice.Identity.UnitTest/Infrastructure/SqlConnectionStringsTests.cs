using Microsoft.Data.SqlClient;
using OmidBank.BackOffice.Identity.Infrastructure.EfSqlServer.Persistence;

namespace OmidBank.BackOffice.Identity.UnitTest.Infrastructure;

/// <summary>QA RES-01/RES-03: a connection string without a timeout gets 5 s; one that sets it keeps it.</summary>
public class SqlConnectionStringsTests
{
    [Fact]
    public void a_missing_connect_timeout_becomes_five_seconds()
    {
        var result = SqlConnectionStrings.WithConnectTimeout("Server=sql,1433;Database=x;User Id=sa;Password=p;TrustServerCertificate=True");

        new SqlConnectionStringBuilder(result).ConnectTimeout.Should().Be(SqlConnectionStrings.DefaultConnectTimeoutSeconds);
    }

    [Fact]
    public void a_given_connect_timeout_is_kept()
    {
        var result = SqlConnectionStrings.WithConnectTimeout("Server=sql;Database=x;Integrated Security=true;Connect Timeout=30");

        new SqlConnectionStringBuilder(result).ConnectTimeout.Should().Be(30);
    }
}
