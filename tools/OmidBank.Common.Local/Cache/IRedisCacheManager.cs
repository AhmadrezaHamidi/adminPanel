using StackExchange.Redis;
using static OmidBank.Common.Enums;

namespace OmidBank.Common.Cache;

public interface IRedisCacheManager
{
    string Read(string key);
    T Read<T>(string key);
    void Write<T>(string key, T value, ECacheTime cacheTime);
    void Remove(string key);
    Task<bool> KeyExistsAsync(string key);
    Task<RedisResult> ScriptEvaluateAsync(string script, RedisKey[] keys = null, RedisValue[] values = null);
}
