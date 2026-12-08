using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace OmidBank.Common.Hosting;

/// <summary>
/// On SIGTERM or Ctrl+C the host fails readiness, waits so callers can leave, then stops background work and the server.
/// Register this last: hosted services stop in reverse order, so the drain runs before the other workers and the server.
/// </summary>
public static class GracefulShutdownExtensions
{
    public const string SectionName = "GracefulShutdown";

    /// <summary>Excluded from <c>/health/live</c>. Liveness stays healthy while the process drains.</summary>
    public const string ReadinessTag = "shutdown";

    public static IHostApplicationBuilder AddGracefulShutdown(this IHostApplicationBuilder builder)
    {
        var section = builder.Configuration.GetSection(SectionName);
        var drainSeconds = Math.Max(0, section.GetValue("DrainDelaySeconds", 10));
        var timeoutSeconds = Math.Max(1, section.GetValue("ShutdownTimeoutSeconds", 30));
        // The drain happens inside the shutdown budget. Leave time afterwards for in-flight work.
        if (timeoutSeconds <= drainSeconds)
            timeoutSeconds = drainSeconds + 15;

        var settings = new Settings(
            TimeSpan.FromSeconds(timeoutSeconds),
            TimeSpan.FromSeconds(drainSeconds));

        builder.Services.Configure<HostOptions>(options => options.ShutdownTimeout = settings.ShutdownTimeout);
        builder.Services.AddSingleton(settings);
        builder.Services.AddSingleton<Gate>();
        builder.Services.AddHostedService<DrainService>();
        builder.Services.AddHealthChecks()
            .AddCheck<ReadinessCheck>("shutdown", tags: [ReadinessTag]);
        return builder;
    }

    private sealed record Settings(TimeSpan ShutdownTimeout, TimeSpan DrainDelay);

    private sealed class Gate
    {
        private int _stopping;

        public bool IsStopping => Volatile.Read(ref _stopping) == 1;

        public bool MarkStopping() => Interlocked.Exchange(ref _stopping, 1) == 0;
    }

    private sealed class ReadinessCheck(Gate gate) : IHealthCheck
    {
        public Task<HealthCheckResult> CheckHealthAsync(
            HealthCheckContext context,
            CancellationToken cancellationToken) =>
            Task.FromResult(gate.IsStopping
                ? HealthCheckResult.Unhealthy("The host is shutting down and is no longer accepting work.")
                : HealthCheckResult.Healthy("The host is accepting work."));
    }

    private sealed class DrainService(
        Gate gate,
        Settings settings,
        IHostApplicationLifetime lifetime,
        ILogger<DrainService> logger) : IHostedService
    {
        public Task StartAsync(CancellationToken cancellationToken)
        {
            lifetime.ApplicationStopped.Register(() => logger.LogInformation("Host shutdown complete."));
            return Task.CompletedTask;
        }

        public async Task StopAsync(CancellationToken cancellationToken)
        {
            if (gate.MarkStopping())
            {
                logger.LogInformation(
                    "Host shutdown started. Readiness is failing so callers can drain. Waiting {DrainSeconds}s before background work stops.",
                    settings.DrainDelay.TotalSeconds);
            }

            try
            {
                await Task.Delay(settings.DrainDelay, cancellationToken);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                logger.LogWarning("Host shutdown drain was cut short by the shutdown timeout.");
            }
        }
    }
}
