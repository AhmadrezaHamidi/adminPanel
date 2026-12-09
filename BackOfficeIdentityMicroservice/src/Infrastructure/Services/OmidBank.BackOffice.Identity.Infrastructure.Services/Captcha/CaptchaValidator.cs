using Microsoft.Extensions.Caching.Distributed;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.Authentication.Abstractions;
using StackExchange.Redis;

namespace OmidBank.BackOffice.Identity.Infrastructure.Services.Captcha;

/// <summary>
/// One use: the stored answer is read and removed in one step before it is compared (pentest WSTG-AUTH-02).
/// With Redis a Lua script does HGET + DEL atomically, so two parallel requests with the same token cannot both read
/// the answer (login review item 9). Without Redis (Development, one process) the cache fallback is used.
/// </summary>
public sealed class CaptchaValidator(
    IDistributedCache cache,
    IServiceProvider services) : ICaptchaValidator
{
    // The Redis cache stores an entry as a hash; "data" is the value. KEYS[1] = full key.
    private const string TakeScript = "local v = redis.call('HGET', KEYS[1], 'data'); redis.call('DEL', KEYS[1]); return v";

    public async Task<bool> ValidateAsync(Guid captchaToken, string? captchaValue, CancellationToken ct)
    {
        if (captchaToken == Guid.Empty || string.IsNullOrWhiteSpace(captchaValue))
            return false;

        var stored = await TakeAsync(CaptchaStore.Key(captchaToken), ct);

        return !string.IsNullOrEmpty(stored)
               && string.Equals(stored, captchaValue.Trim(), StringComparison.OrdinalIgnoreCase);
    }

    private async Task<string?> TakeAsync(string key, CancellationToken ct)
    {
        if (services.GetService(typeof(IConnectionMultiplexer)) is IConnectionMultiplexer redis)
        {
            var fullKey = CaptchaStore.RedisInstanceName + key;
            var value = await redis.GetDatabase().ScriptEvaluateAsync(TakeScript, [(RedisKey)fullKey]);
            return value.IsNull ? null : (string?)value;
        }

        var stored = await cache.GetStringAsync(key, ct);
        await cache.RemoveAsync(key, ct);
        return stored;
    }
}
