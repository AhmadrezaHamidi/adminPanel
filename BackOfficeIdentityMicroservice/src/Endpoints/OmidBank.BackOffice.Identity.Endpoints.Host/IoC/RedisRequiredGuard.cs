namespace OmidBank.BackOffice.Identity.Endpoints.Host.IoC;

/// <summary>
/// QA (Redis dependency): without ConnectionStrings:Redis the captcha lives in one instance's memory and a logout is not
/// announced to the other services (NoSessionRevocationPublisher). That was silent; on Staging and Production the
/// service now refuses to start instead. Development and tests keep working without Redis.
/// </summary>
internal sealed class RedisRequiredGuard(IHostEnvironment environment) : IHostedService
{
    public Task StartAsync(CancellationToken cancellationToken) =>
        environment.IsProduction() || environment.IsStaging()
            ? throw new InvalidOperationException(
                "ConnectionStrings:Redis is empty. Staging/Production need Redis for the captcha and for announcing logouts to other services.")
            : Task.CompletedTask;

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
