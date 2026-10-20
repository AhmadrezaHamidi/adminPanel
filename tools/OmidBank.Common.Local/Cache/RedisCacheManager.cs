using System.Collections.Concurrent;
using System.Text.Json;
using Microsoft.Extensions.Configuration;
using StackExchange.Redis;
using static OmidBank.Common.Enums;

namespace OmidBank.Common.Cache;

/// <summary>
/// Redis from "RedisSetting" (Host, Port, Password). LOCAL DEV: when Host is empty or unreachable, values are kept
/// in memory (single process), so login/session flows still work without Redis.
/// </summary>
public sealed class RedisCacheManager : IRedisCacheManager
{
    private readonly IDatabase _database;
    private readonly ConcurrentDictionary<string, (string Value, DateTime ExpiresAt)> _memory = new();

    public RedisCacheManager(IConfiguration configuration)
    {
        var host = configuration["RedisSetting:Host"];
        if (string.IsNullOrWhiteSpace(host))
            return;
        try
        {
            var options = ConfigurationOptions.Parse($"{host}:{configuration["RedisSetting:Port"] ?? "6379"}");
            options.Password = configuration["RedisSetting:Password"];
            options.AbortOnConnectFail = true;
            options.ConnectTimeout = int.TryParse(configuration["RedisSetting:ConnectTimeout"], out var t) ? t : 2000;
            _database = ConnectionMultiplexer.Connect(options).GetDatabase();
        }
        catch (RedisConnectionException)
        {
            _database = null;
        }
    }

    public string Read(string key)
    {
        if (_database is not null)
            return _database.StringGet(key);
        return _memory.TryGetValue(key, out var item) && item.ExpiresAt > DateTime.UtcNow ? item.Value : null;
    }

    public T Read<T>(string key)
    {
        var value = Read(key);
        if (value is null) return default;
        if (typeof(T) == typeof(string) || typeof(T) == typeof(object)) return (T)(object)value;
        return JsonSerializer.Deserialize<T>(value);
    }

    public void Write<T>(string key, T value, ECacheTime cacheTime)
    {
        var text = value as string ?? JsonSerializer.Serialize(value);
        var expiry = TimeSpan.FromMinutes((int)cacheTime);
        if (_database is not null)
            _database.StringSet(key, text, expiry);
        else
            _memory[key] = (text, DateTime.UtcNow.Add(expiry));
    }

    public void Remove(string key)
    {
        if (_database is not null)
            _database.KeyDelete(key);
        else
            _memory.TryRemove(key, out _);
    }

    public Task<bool> KeyExistsAsync(string key) =>
        _database is not null ? _database.KeyExistsAsync(key) : Task.FromResult(Read(key) is not null);

    public Task<RedisResult> ScriptEvaluateAsync(string script, RedisKey[] keys = null, RedisValue[] values = null) =>
        _database is not null
            ? _database.ScriptEvaluateAsync(script, keys, values)
            : Task.FromResult(RedisResult.Create(RedisValue.Null));
}
