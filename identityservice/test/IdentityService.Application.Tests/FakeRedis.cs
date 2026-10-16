using OmidBank.Common.Cache;
using static OmidBank.Common.Enums;

namespace IdentityService.Application.Tests;

/// <summary>IRedisCacheManager در حافظه.</summary>
public sealed class FakeRedis : IRedisCacheManager
{
    public Dictionary<string, string> Store { get; } = new();
    public string Read(string key) => Store.TryGetValue(key, out var v) ? v : null;
    public void Write(string key, string value, ECacheTime time) => Store[key] = value;
    public void Remove(string key) => Store.Remove(key);
}
