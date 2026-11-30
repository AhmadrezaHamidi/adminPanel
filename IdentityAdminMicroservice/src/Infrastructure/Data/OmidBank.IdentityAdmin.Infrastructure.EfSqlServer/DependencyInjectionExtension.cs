using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using OmidBank.Common.Data.Abstraction;
using OmidBank.IdentityAdmin.Infrastructure.EfSqlServer.Persistence;

namespace OmidBank.IdentityAdmin.Infrastructure.EfSqlServer;

public static class DependencyInjectionExtension
{
    public const string MigrationsAssemblyName = "OmidBank.IdentityAdmin.Infrastructure.EfCoreMigration";

    public static IServiceCollection AddPersistence(this IServiceCollection services, IConfiguration config)
    {
        var connectionString = config.GetConnectionString("DefaultConnection")
            ?? config.GetConnectionString("Default")
            ?? throw new InvalidOperationException("Connection string 'DefaultConnection' or 'Default' was not found.");

        var executionStrategy = SqlServerExecutionStrategyOptions.From(config);
        services.AddDbContext<AppDbContext>(opt => opt.UseIdentityAdminSqlServer(connectionString, executionStrategy));
        services.AddScoped<IUnitOfWork, EfCoreUnitOfWork>();

        services.Scan(scan => scan
            .FromAssemblyOf<AppDbContext>()
            .AddClasses(classes => classes.Where(t => t.Name.EndsWith("Repository")))
            .AsMatchingInterface()
            .WithScopedLifetime());

        return services;
    }

    public static DbContextOptionsBuilder UseIdentityAdminSqlServer(
        this DbContextOptionsBuilder optionsBuilder,
        string connectionString,
        SqlServerExecutionStrategyOptions executionStrategy) =>
        optionsBuilder.UseSqlServer(connectionString, sqlServer =>
        {
            sqlServer.MigrationsAssembly(MigrationsAssemblyName);
            sqlServer.ExecutionStrategy(dependencies =>
                new SqlServerDatabaseExecutionStrategy(dependencies, executionStrategy));
        });
}
