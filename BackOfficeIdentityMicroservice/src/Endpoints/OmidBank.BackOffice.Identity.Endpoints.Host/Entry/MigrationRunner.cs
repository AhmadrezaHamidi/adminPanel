using Microsoft.EntityFrameworkCore;
using OmidBank.BackOffice.Identity.Endpoints.Host.IoC;
using OmidBank.BackOffice.Identity.Infrastructure.EfSqlServer;

namespace OmidBank.BackOffice.Identity.Endpoints.Host.Entry;

public static class MigrationRunner
{
    public static async Task<int> RunAsync(string[] args)
    {
        var builder = Microsoft.Extensions.Hosting.Host.CreateApplicationBuilder(args);
        builder.Services.InitializeBusinessDependency(builder.Configuration);

        using var host = builder.Build();
        await using var scope = host.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var logger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger("MigrationRunner");

        logger.LogInformation("Applying database migrations...");
        await db.Database.MigrateAsync();
        logger.LogInformation("Database migrations applied successfully.");
        return 0;
    }
}
