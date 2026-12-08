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
    private RedisChannel? _channel;

    public async Task StartAsync(CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(options.Value.RevocationChannel))
            return;

        _channel = RedisChannel.Literal(options.Value.RevocationChannel);
        var queue = await redis.GetSubscriber().SubscribeAsync(_channel.Value);
        queue.OnMessage(message => OnRevokedAsync(message.Message));
    }

    public async Task StopAsync(CancellationToken cancellationToken)
    {
        if (_channel is { } channel)
            await redis.GetSubscriber().UnsubscribeAsync(channel);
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
