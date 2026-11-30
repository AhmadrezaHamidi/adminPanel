using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json;
using OmidBank.Common.Cache.Abstraction;
using OmidBank.Common.Cache.Enums;
using OmidBank.Common.Observability.CommonLogging;
using StackExchange.Redis;

namespace OmidBank.Common.Cache.Service;

public class CacheService(
    IDistributedCache cache,
    ILogger<CacheService> logger,
    IEnumerable<IConnectionMultiplexer> redisServers) : ICacheService
{
    private const string CacheName = "distributed";
    private readonly IConnectionMultiplexer? _redis = redisServers.FirstOrDefault();

    public async Task<string?> ReadAsync(string cacheKey)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(cacheKey);

        var value = await cache.GetStringAsync(cacheKey);
        if (value is null)
            CommonCacheLog.CacheMiss(logger, CacheName, cacheKey);
        else
            CommonCacheLog.CacheHit(logger, CacheName, cacheKey);

        return value;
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

    public Task WriteAsync(string cacheKey, object cacheValue, int secondTime) =>
        WriteCoreAsync(cacheKey, JsonConvert.SerializeObject(cacheValue), TimeSpan.FromSeconds(secondTime));

    public async Task<bool> TryWriteIfNotExistsAsync(string cacheKey, string cacheValue, int secondTime)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(cacheKey);
        var expiry = TimeSpan.FromSeconds(Math.Max(1, secondTime));

        if (_redis is not null)
        {
            try
            {
                return await _redis.GetDatabase().StringSetAsync(cacheKey, cacheValue, expiry, When.NotExists);
            }
            catch (Exception exception)
            {
                CommonCacheLog.CacheSetFailed(logger, CacheName, cacheKey, exception);
                throw;
            }
        }

        if (await cache.GetStringAsync(cacheKey) is not null)
            return false;

        await WriteCoreAsync(cacheKey, cacheValue, expiry);
        return true;
    }

    public async Task RemoveAsync(string cacheKey)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(cacheKey);
        await cache.RemoveAsync(cacheKey);

        // TryWriteIfNotExistsAsync writes straight to Redis, outside IDistributedCache, so it must be removed there too.
        if (_redis is not null)
            await _redis.GetDatabase().KeyDeleteAsync(cacheKey);
    }

    public void Remove(string cacheKey)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(cacheKey);
        cache.Remove(cacheKey);
        _redis?.GetDatabase().KeyDelete(cacheKey);
    }

    public Task ClearAsync() =>
        throw new NotSupportedException("IDistributedCache cannot enumerate keys. Remove entries by key.");

    private async Task WriteCoreAsync(string cacheKey, string cacheValue, TimeSpan expiration)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(cacheKey);

        try
        {
            await cache.SetStringAsync(cacheKey, cacheValue, new DistributedCacheEntryOptions
            {
                AbsoluteExpirationRelativeToNow = expiration
            });
        }
        catch (Exception exception)
        {
            CommonCacheLog.CacheSetFailed(logger, CacheName, cacheKey, exception);
            throw;
        }
    }
}
