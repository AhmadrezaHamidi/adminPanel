using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using OmidBank.BackOffice.Identity.Infrastructure.EfSqlServer;

namespace OmidBank.BackOffice.Identity.Endpoints.Host.Development;

/// <summary>Local run conveniences. Nothing here is registered or run outside the Development environment.</summary>
public static class DevelopmentDatabase
{
    public static IServiceCollection AddDevelopmentTools(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<DevelopmentOptions>(configuration.GetSection(DevelopmentOptions.SectionName));
        services.AddScoped<DevelopmentDataSeeder>();
        return services;
    }

    /// <summary>Otp:TestMode makes every code 123456 and sends no SMS: Development and Staging only.</summary>
    public static void EnsureTestModeNotInProduction(IConfiguration configuration, IHostEnvironment environment)
    {
        if (environment.IsDevelopment() || environment.IsStaging())
            return;

        if (configuration.GetValue<bool>("Otp:TestMode"))
            throw new InvalidOperationException(
                $"Otp:TestMode is only allowed in Development or Staging, not in '{environment.EnvironmentName}'.");
    }

    /// <summary>Before Kestrel listens, so the first request already finds the tables and the admin.</summary>
    public static async Task PrepareAsync(WebApplication app)
    {
        var options = app.Services.GetRequiredService<IOptions<DevelopmentOptions>>().Value;
        if (!options.ApplyMigrations && !options.SeedData)
            return;

        await using var scope = app.Services.CreateAsyncScope();
        if (options.ApplyMigrations)
            await scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.MigrateAsync();

        if (options.SeedData)
            await scope.ServiceProvider.GetRequiredService<DevelopmentDataSeeder>().SeedAsync(CancellationToken.None);
    }
}
