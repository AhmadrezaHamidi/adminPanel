using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json;
using OmidBank.Common.Cache.Abstraction;
using OmidBank.Common.Cache.Enums;
using StackExchange.Redis;

namespace OmidBank.Common.Cache.Service;

public class CacheService(
    IDistributedCache cache,
    ILogger<CacheService> logger,
    IEnumerable<IConnectionMultiplexer> redisServers) : ICacheService
{
    private readonly IConnectionMultiplexer? _redis = redisServers.FirstOrDefault();

    public async Task<string?> ReadAsync(string cacheKey)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(cacheKey);

        return await cache.GetStringAsync(cacheKey);
    }

    public async Task<T?> ReadAsync<T>(string cacheKey)
    {
        var value = await ReadAsync(cacheKey);
        if (value is null)
            return default;

        if (typeof(T) == typeof(string))
            return (T)(object)value;

        return JsonConvert.DeserializeObject<T>(value);
    }

    public Task WriteAsync(string cacheKey, object cacheValue, ECacheTime cacheTime) =>
        WriteCoreAsync(cacheKey, JsonConvert.SerializeObject(cacheValue), TimeSpan.FromMinutes((int)cacheTime));

    public Task WriteAsync(string cacheKey, string cacheValue, ECacheTime cacheTime) =>
        WriteCoreAsync(cacheKey, cacheValue, TimeSpan.FromMinutes((int)cacheTime));

    public Task WriteAsync(string cacheKey, object cacheValue, int secondTime) =>WriteCoreAsync(cacheKey, JsonConvert.SerializeObject(cacheValue), TimeSpan.FromSeconds(secondTime));

    public async Task<bool> TryWriteIfNotExistsAsync(string cacheKey, string cacheValue, int secondTime)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(cacheKey);
        var expiry = TimeSpan.FromSeconds(Math.Max(1, secondTime));

        if (_redis is not null)
        {
            return await _redis.GetDatabase().StringSetAsync(cacheKey, cacheValue, expiry, When.NotExists);
        }

        if (await cache.GetStringAsync(cacheKey) is not null)
            return false;

        await WriteCoreAsync(cacheKey, cacheValue, expiry);
        return true;
    }

    public Task RemoveAsync(string cacheKey)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(cacheKey);
        return cache.RemoveAsync(cacheKey);
    }

    public void Remove(string cacheKey)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(cacheKey);
        cache.Remove(cacheKey);
    }

    public Task ClearAsync() =>
        throw new NotSupportedException("IDistributedCache cannot enumerate keys. Remove entries by key.");

    private async Task WriteCoreAsync(string cacheKey, string cacheValue, TimeSpan expiration)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(cacheKey);

        await cache.SetStringAsync(cacheKey, cacheValue, new DistributedCacheEntryOptions
        {
            AbsoluteExpirationRelativeToNow = expiration
        });
    }
}
