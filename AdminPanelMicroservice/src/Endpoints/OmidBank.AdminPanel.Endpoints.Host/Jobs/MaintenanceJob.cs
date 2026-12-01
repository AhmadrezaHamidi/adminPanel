using Microsoft.Extensions.Options;
using OmidBank.AdminPanel.Core.Contracts.Services.AccessReviews.Abstractions;
using OmidBank.AdminPanel.Core.Contracts.Services.Approvals.Abstractions;
using OmidBank.AdminPanel.Core.Contracts.Services.PanelUsers.Abstractions;

namespace OmidBank.AdminPanel.Endpoints.Host.Jobs;

/// <summary>Settings of <see cref="MaintenanceJob"/> (section <c>Maintenance</c>).</summary>
public sealed class MaintenanceOptions
{
    public const string SectionName = "Maintenance";

    public bool Enabled { get; set; } = true;

    /// <summary>Time between two runs.</summary>
    public TimeSpan Interval { get; set; } = TimeSpan.FromHours(1);

    /// <summary>Active users with no login for this long are suspended; <c>null</c> turns it off.</summary>
    public TimeSpan? DormantAfter { get; set; } = TimeSpan.FromDays(90);
}

/// <summary>
/// Template: one simple background job (no Hangfire in this project) that, on every <see cref="MaintenanceOptions.Interval"/>,
/// expires overdue approval requests, suspends dormant users and closes access reviews past their deadline. Each task
/// runs in its own scope, and a failing task is logged without stopping the others or the next run.
/// </summary>
public sealed class MaintenanceJob(
    IServiceScopeFactory scopeFactory,
    IOptions<MaintenanceOptions> options,
    ILogger<MaintenanceJob> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var settings = options.Value;
        if (!settings.Enabled)
            return;

        using var timer = new PeriodicTimer(settings.Interval);
        do
        {
            await RunAsync("expire approvals", (sp, ct) => sp.GetRequiredService<IApprovalService>().ExpireDueAsync(ct), stoppingToken);
            if (settings.DormantAfter is { } idle)
                await RunAsync("suspend dormant users", (sp, ct) => sp.GetRequiredService<IPanelUserService>().SuspendDormantAsync(idle, ct), stoppingToken);
            await RunAsync("close access reviews", (sp, ct) => sp.GetRequiredService<IAccessReviewService>().CloseDueAsync(ct), stoppingToken);
        }
        while (await timer.WaitForNextTickAsync(stoppingToken));
    }

    private async Task RunAsync(string name, Func<IServiceProvider, CancellationToken, Task<int>> task, CancellationToken ct)
    {
        try
        {
            await using var scope = scopeFactory.CreateAsyncScope();
            var count = await task(scope.ServiceProvider, ct);
            if (count > 0)
                logger.LogInformation("Maintenance: {Task} changed {Count} record(s)", name, count);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            logger.LogError(exception, "Maintenance: {Task} failed", name);
        }
    }
}
