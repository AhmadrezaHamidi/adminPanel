using Microsoft.AspNetCore.HttpOverrides;
using OmidBank.BackOffice.Identity.Endpoints.Host.Development;
using OmidBank.BackOffice.Identity.Endpoints.Host.ErrorHandling;
using OmidBank.BackOffice.Identity.Endpoints.Host.HealthCheck;
using OmidBank.BackOffice.Identity.Endpoints.Host.IoC;
using OmidBank.BackOffice.Identity.Endpoints.Host.Jobs;
using OmidBank.BackOffice.Identity.Endpoints.Host.RateLimiting;
using OmidBank.BackOffice.Identity.Endpoints.WebApi.Security;
using OmidBank.BackOffice.Identity.Infrastructure.Services.Development;
using Scalar.AspNetCore;

namespace OmidBank.BackOffice.Identity.Endpoints.Host.Entry;

/// <summary>
/// API pipeline helpers. <see cref="WebApplication.CreateBuilder"/> must stay in Program entry for WebApplicationFactory.
/// </summary>
public static class ApiHostRunner
{
    public static void ConfigureServices(WebApplicationBuilder builder)
    {
        if (builder.Environment.IsDevelopment())
            builder.Configuration.AddJsonFile("appsettings.Local.json", optional: true, reloadOnChange: true);

        // Stage/Production: real SMS, Shahkar, Redis and SQL or no start (docs/README.deploy.fa.md).
        if (!builder.Environment.IsDevelopment())
            ExternalServicesGuard.EnsureReady(builder.Configuration, builder.Environment.EnvironmentName);

        builder.Services.Initialize(builder.Configuration);
        // Development: nothing leaves the machine (fixed login code 123456, no SMS, Shahkar always matches).
        if (builder.Environment.IsDevelopment() && builder.Configuration.GetValue("Development:UseMocks", true))
            builder.Services.AddDevelopmentMocks();
        builder.Services.Configure<MaintenanceOptions>(builder.Configuration.GetSection(MaintenanceOptions.SectionName));
        builder.Services.AddHostedService<MaintenanceJob>();
        builder.Services.AddHostedService<SecurityAlertJob>();
        builder.Services.AddLoginRateLimit(builder.Configuration);
        builder.Services.Configure<IpAllowlistOptions>(builder.Configuration.GetSection(IpAllowlistOptions.SectionName));
        if (builder.Environment.IsDevelopment())
            builder.Services.AddDevelopmentTools(builder.Configuration);
    }

    /// <summary>Development only: migrations and the first admin, as configured in the "Development" section.</summary>
    public static Task PrepareAsync(WebApplication app) =>
        app.Environment.IsDevelopment() ? DevelopmentDatabase.PrepareAsync(app) : Task.CompletedTask;

    public static void ConfigurePipeline(WebApplication app)
    {
        // Behind the gateway: the client's IP for the throttle and the security events (KnownProxies in config).
        app.UseForwardedHeaders(ForwardedHeadersFrom(app.Configuration));
        // Only the bank's networks / VPN (IpRestriction:AllowedNetworks), right after the real client IP is known.
        app.UseMiddleware<IpAllowlistMiddleware>();

        // 404/405/429/500 in the same JSON envelope as the other errors (pentest: no empty bodies or stack traces).
        app.UseErrorEnvelope();

        app.UseHttpsRedirection();
        app.UseCors(IoCInitialization.CorsPolicy);
        app.UseRateLimiter();

        app.UseMiddleware<SecurityEventMiddleware>();

        app.MapControllers();
        app.AddHealthCheckFeature();

        if (app.Environment.IsDevelopment())
        {
            app.MapOpenApi();
            app.MapScalarApiReference();
        }
    }

    /// <summary>
    /// X-Forwarded-For is trusted only from the gateway (Kong): its network in "ForwardedHeaders:KnownNetworks"
    /// (CIDR, e.g. 172.28.0.0/16). Without an entry only loopback is trusted and the header is ignored.
    /// </summary>
    private static ForwardedHeadersOptions ForwardedHeadersFrom(IConfiguration configuration)
    {
        var options = new ForwardedHeadersOptions
        {
            ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto,
            ForwardLimit = 1
        };

        foreach (var network in configuration.GetSection("ForwardedHeaders:KnownNetworks").Get<string[]>() ?? [])
            options.KnownIPNetworks.Add(System.Net.IPNetwork.Parse(network));

        return options;
    }
}
