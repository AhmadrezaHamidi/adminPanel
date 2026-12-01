using OmidBank.Common.Cache.Enums;

namespace OmidBank.Common.Cache.Abstraction;

public interface ICacheService
{
    Task<string?> ReadAsync(string cacheKey);
    Task<T?> ReadAsync<T>(string cacheKey);
    Task WriteAsync(string cacheKey, object cacheValue, ECacheTime cacheTime);
    Task WriteAsync(string cacheKey, string cacheValue, ECacheTime cacheTime);
    Task WriteAsync(string cacheKey, object cacheValue, int secondTime);
    Task<bool> TryWriteIfNotExistsAsync(string cacheKey, string cacheValue, int secondTime);
    Task RemoveAsync(string cacheKey);
    void Remove(string cacheKey);
    Task ClearAsync();
}
