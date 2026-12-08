using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.Extensions.Configuration;
using OmidBank.BackOffice.Identity.Infrastructure.EfSqlServer;
using OmidBank.BackOffice.Identity.Infrastructure.EfSqlServer.Persistence;

namespace OmidBank.BackOffice.Identity.Infrastructure.EfCoreMigration;

public sealed class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<AppDbContext>
{
    public AppDbContext CreateDbContext(string[] args)
    {
        var environment = GetArgument(args, "--environment")
            ?? Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT")
            ?? "Development";
        var configurationPath =
            GetArgument(args, "--configuration-path")
            ?? throw new InvalidOperationException(
                "Pass the Host configuration directory using '--configuration-path'.");

        var configuration = new ConfigurationBuilder()
            .SetBasePath(configurationPath)
            .AddJsonFile("appsettings.json", optional: false)
            .AddJsonFile($"appsettings.{environment}.json", optional: true)
            .AddEnvironmentVariables()
            .Build();

        var connectionString = configuration.GetConnectionString("DefaultConnection");

        if (string.IsNullOrWhiteSpace(connectionString))
            throw new InvalidOperationException("Connection string 'DefaultConnection' was not found.");

        var optionsBuilder = new DbContextOptionsBuilder<AppDbContext>();
        optionsBuilder.UseBackOfficeIdentitySqlServer(connectionString, SqlServerExecutionStrategyOptions.From(configuration));

        return new AppDbContext(optionsBuilder.Options);
    }

    private static string? GetArgument(string[] args, string name)
    {
        var index = Array.IndexOf(args, name);
        return index >= 0 && index + 1 < args.Length ? args[index + 1] : null;
    }
}
