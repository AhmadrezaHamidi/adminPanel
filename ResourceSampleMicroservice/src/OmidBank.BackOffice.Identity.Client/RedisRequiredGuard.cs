using Microsoft.Extensions.Hosting;

namespace OmidBank.BackOffice.Identity.Client;

/// <summary>
/// QA (Redis dependency): without ConnectionStrings:Redis this service never hears about logouts and keeps a revoked
/// session for up to CacheSeconds. That was silent; on Staging and Production the service now refuses to start instead.
/// Development and tests keep working with the memory cache only.
/// </summary>
internal sealed class RedisRequiredGuard(IHostEnvironment environment) : IHostedService
{
    public Task StartAsync(CancellationToken cancellationToken) =>
        environment.IsProduction() || environment.IsStaging()
            ? throw new InvalidOperationException(
                "ConnectionStrings:Redis is empty. Staging/Production need Redis to hear BackOfficeIdentity logouts at once.")
            : Task.CompletedTask;

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
