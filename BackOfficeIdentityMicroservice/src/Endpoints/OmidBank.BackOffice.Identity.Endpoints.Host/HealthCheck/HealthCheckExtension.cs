using System.Text;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Newtonsoft.Json;
using OmidBank.BackOffice.Identity.Infrastructure.EfSqlServer.Persistence;

namespace OmidBank.BackOffice.Identity.Endpoints.Host.HealthCheck;

public static class HealthCheckExtension
{
    public static IEndpointRouteBuilder AddHealthCheckFeature(this IEndpointRouteBuilder app)
    {
        // Liveness says the process answers; a database outage must not make the orchestrator restart every pod.
        app.MapHealthChecks("/health/live", new HealthCheckOptions { Predicate = _ => false });
        app.MapHealthChecks("/health/ready", new HealthCheckOptions
        {
            Predicate = _ => true,
            ResponseWriter = async (context, report) =>
            {
                context.Response.ContentType = "application/json";
                var result = new
                {
                    status = report.Status.ToString(),
                    checks = report.Entries.Select(e => new
                    {
                        name = e.Key,
                        status = e.Value.Status.ToString(),
                        duration = e.Value.Duration.ToString(),
                        description = e.Value.Description
                    })
                };

                await context.Response.WriteAsync(JsonConvert.SerializeObject(result), Encoding.UTF8);
            }
        });
        return app;
    }

    public static IServiceCollection AddHealthCheckExtension(this IServiceCollection services, IConfiguration configuration)
    {
        var sqlConnection = configuration.GetConnectionString("DefaultConnection");
        var smsBaseUrl = configuration["Sms:BaseUrl"];

        var healthChecks = services.AddHealthChecks()
            .AddCheck("Configuration", () =>
            {
                var missing = new List<string>();
                if (string.IsNullOrEmpty(sqlConnection))
                    missing.Add("'Sql connection string'");
                if (string.IsNullOrEmpty(smsBaseUrl) && !configuration.GetValue<bool>("Otp:TestMode"))
                    missing.Add("'Sms:BaseUrl'");

                return missing.Count > 0
                    ? HealthCheckResult.Unhealthy($"Missing configuration: {string.Join(',', missing)}")
                    : HealthCheckResult.Healthy("Sql-server and SMS are configured");
            });

        if (!string.IsNullOrEmpty(sqlConnection))
            // QA RES-01: answer 503 within a few seconds when SQL Server is down (was 14.6 s).
            healthChecks.AddSqlServer(SqlConnectionStrings.WithConnectTimeout(sqlConnection), name: "sql-server",
                failureStatus: HealthStatus.Unhealthy, tags: ["db", "sql", "sql-server"], timeout: TimeSpan.FromSeconds(3));

        return services;
    }
}
