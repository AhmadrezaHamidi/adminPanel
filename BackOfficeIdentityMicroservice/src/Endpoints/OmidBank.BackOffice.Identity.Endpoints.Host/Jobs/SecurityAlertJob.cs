using Microsoft.Extensions.Options;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.SecurityAlerts;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.SecurityAlerts.Abstractions;

namespace OmidBank.BackOffice.Identity.Endpoints.Host.Jobs;

/// <summary>Runs <see cref="ISecurityAlertService"/> every <see cref="SecurityAlertOptions.Interval"/>; a failing run is logged and the next one still happens.</summary>
public sealed class SecurityAlertJob(
    IServiceScopeFactory scopeFactory,
    IOptions<SecurityAlertOptions> options,
    ILogger<SecurityAlertJob> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var settings = options.Value;
        if (!settings.Enabled)
            return;

        using var timer = new PeriodicTimer(settings.Interval);
        do
        {
            try
            {
                await using var scope = scopeFactory.CreateAsyncScope();
                await scope.ServiceProvider.GetRequiredService<ISecurityAlertService>().EvaluateAsync(stoppingToken);
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                logger.LogError(exception, "Security alert run failed");
            }
        }
        while (await timer.WaitForNextTickAsync(stoppingToken));
    }
}
