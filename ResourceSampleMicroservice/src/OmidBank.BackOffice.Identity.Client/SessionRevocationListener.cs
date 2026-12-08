using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using StackExchange.Redis;

namespace OmidBank.BackOffice.Identity.Client;

/// <summary>
/// گوش دادن به کانال Redis «admin-panel:sessions:revoked». BackOfficeIdentity بعد از خروج، غیرفعال‌سازی، ریست رمز یا تغییر نقش
/// شناسهٔ کاربر را منتشر می‌کند و همهٔ نمونه‌های همهٔ سرویس‌ها کش آن کاربر را همان لحظه پاک می‌کنند؛
/// بدون این پیام، تغییر حداکثر بعد از CacheSeconds اعمال می‌شود.
/// </summary>
public sealed class SessionRevocationListener(
    IConnectionMultiplexer redis,
    PanelAccessCache accessCache,
    IOptions<BackOfficeIdentityAuthOptions> options,
    ILogger<SessionRevocationListener> logger) : IHostedService
{
    /// <summary>Wait between subscribe attempts while Redis is down at start.</summary>
    internal static TimeSpan RetryDelay { get; set; } = TimeSpan.FromSeconds(5);

    private readonly CancellationTokenSource _stopping = new();
    private RedisChannel? _channel;
    private Task _subscribing = Task.CompletedTask;

    /// <summary>
    /// QA RES-14: Redis down at start no longer stops the service from starting. The subscription is retried in the
    /// background; until it succeeds the service runs on its cache lifetime (CacheSeconds) only, and says so in the log.
    /// Once subscribed, StackExchange.Redis subscribes again by itself after a reconnect (RES-15).
    /// </summary>
    public Task StartAsync(CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(options.Value.RevocationChannel))
            return Task.CompletedTask;

        _channel = RedisChannel.Literal(options.Value.RevocationChannel);
        _subscribing = SubscribeUntilDoneAsync(_channel.Value, _stopping.Token);
        return Task.CompletedTask;
    }

    public async Task StopAsync(CancellationToken cancellationToken)
    {
        await _stopping.CancelAsync();
        try
        {
            await _subscribing;
            if (_channel is { } channel && redis.IsConnected)
                await redis.GetSubscriber().UnsubscribeAsync(channel);
        }
        catch (Exception exception) when (exception is OperationCanceledException or RedisException)
        {
            // stopping: nothing more to do
        }
    }

    private async Task SubscribeUntilDoneAsync(RedisChannel channel, CancellationToken ct)
    {
        for (var attempt = 1; !ct.IsCancellationRequested; attempt++)
        {
            try
            {
                var queue = await redis.GetSubscriber().SubscribeAsync(channel);
                queue.OnMessage(message => OnRevokedAsync(message.Message));
                if (attempt > 1)
                    logger.LogInformation("Subscribed to session revocation channel {Channel} after {Attempts} attempts.",
                        channel, attempt);
                return;
            }
            catch (Exception exception) when (exception is RedisException or TimeoutException)
            {
                logger.LogWarning(exception,
                    "Redis is not reachable: logouts reach this instance only after the cache lifetime. Retrying in {Delay}.",
                    RetryDelay);
            }

            await Task.Delay(RetryDelay, ct).ContinueWith(_ => { }, TaskScheduler.Default);
        }
    }

    internal async Task OnRevokedAsync(RedisValue message)
    {
        if (!Guid.TryParse(message.ToString(), out var userId))
        {
            logger.LogWarning("Ignored a session revocation message that is not a user id.");
            return;
        }

        await accessCache.ForgetUserAsync(userId);
        logger.LogInformation("Panel access cache cleared for user {UserId}.", userId);
    }
}
