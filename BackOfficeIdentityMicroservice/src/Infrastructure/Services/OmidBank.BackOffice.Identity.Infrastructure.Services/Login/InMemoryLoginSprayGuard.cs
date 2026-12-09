using System.Collections.Concurrent;
using Microsoft.Extensions.Options;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.Authentication.Abstractions;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.Authentication.Options;

namespace OmidBank.BackOffice.Identity.Infrastructure.Services.Login;

/// <summary>Development / single instance: same rule as <see cref="RedisLoginSprayGuard"/>, counted in memory.</summary>
public sealed class InMemoryLoginSprayGuard(IOptions<LoginOptions> options, TimeProvider time) : ILoginSprayGuard
{
    private sealed class Entry { public readonly HashSet<string> Names = []; public DateTimeOffset Expires; }

    private readonly ConcurrentDictionary<string, Entry> _byIp = new();

    public Task<bool> IsLockedAsync(string? ipAddress, CancellationToken ct)
    {
        if (options.Value.SprayMaxUserNames <= 0 || string.IsNullOrWhiteSpace(ipAddress)
            || !_byIp.TryGetValue(ipAddress, out var entry))
            return Task.FromResult(false);
        lock (entry)
            return Task.FromResult(entry.Expires > time.GetUtcNow() && entry.Names.Count >= options.Value.SprayMaxUserNames);
    }

    public Task RecordFailureAsync(string? ipAddress, string normalizedUserName, CancellationToken ct)
    {
        if (options.Value.SprayMaxUserNames <= 0 || string.IsNullOrWhiteSpace(ipAddress))
            return Task.CompletedTask;
        var now = time.GetUtcNow();
        var entry = _byIp.GetOrAdd(ipAddress, _ => new Entry());
        lock (entry)
        {
            if (entry.Expires <= now)
                entry.Names.Clear();
            entry.Names.Add(normalizedUserName);
            entry.Expires = now + options.Value.SprayWindow;
        }
        return Task.CompletedTask;
    }
}
