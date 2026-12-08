using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using OmidBank.Common.Data.Abstraction;
using OmidBank.BackOffice.Identity.Infrastructure.EfSqlServer.Persistence;

namespace OmidBank.BackOffice.Identity.Infrastructure.EfSqlServer;

public static class DependencyInjectionExtension
{
    public const string MigrationsAssemblyName = "OmidBank.BackOffice.Identity.Infrastructure.EfCoreMigration";

    public static IServiceCollection AddPersistence(this IServiceCollection services, IConfiguration config)
    {
        var connectionString = config.GetConnectionString("DefaultConnection")
            ?? config.GetConnectionString("Default")
            ?? throw new InvalidOperationException("Connection string 'DefaultConnection' or 'Default' was not found.");

        var executionStrategy = SqlServerExecutionStrategyOptions.From(config);
        services.AddDbContext<AppDbContext>(opt => opt.UseBackOfficeIdentitySqlServer(connectionString, executionStrategy));
        services.AddScoped<AggregateTracker>();
        services.AddScoped<IUnitOfWork, EfCoreUnitOfWork>();

        services.Scan(scan => scan
            .FromAssemblyOf<AppDbContext>()
            .AddClasses(classes => classes.Where(t => t.Name.EndsWith("Repository")))
            .AsMatchingInterface()
            .WithScopedLifetime());

        return services;
    }

    public static DbContextOptionsBuilder UseBackOfficeIdentitySqlServer(
        this DbContextOptionsBuilder optionsBuilder,
        string connectionString,
        SqlServerExecutionStrategyOptions executionStrategy) =>
        optionsBuilder.UseSqlServer(SqlConnectionStrings.WithConnectTimeout(connectionString), sqlServer =>
        {
            sqlServer.MigrationsAssembly(MigrationsAssemblyName);
            sqlServer.ExecutionStrategy(dependencies =>
                new SqlServerDatabaseExecutionStrategy(dependencies, executionStrategy));
        });
}
