using System.Collections.Concurrent;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Caching.Hybrid;
using Microsoft.Extensions.Options;

namespace OmidBank.BackOffice.Identity.Client;

/// <summary>
/// کش دو لایه (HybridCache): L1 در حافظهٔ همین نمونه، L2 در Redis و مشترک بین همهٔ نمونه‌ها.
/// <list type="bullet">
/// <item>کلید = SHA-256 شناسهٔ نشست و User-Agent؛ خود شناسه هرگز در Redis نوشته نمی‌شود.</item>
/// <item>چند درخواست هم‌زمان با یک نشست فقط یک بار BackOfficeIdentity را صدا می‌زنند (stampede protection).</item>
/// <item>«رد شد» هم کش می‌شود: نشست بسته‌شده دوباره باز نمی‌شود.</item>
/// <item>خطای BackOfficeIdentity کش نمی‌شود؛ درخواست بعدی دوباره امتحان می‌کند.</item>
/// <item>پیام لغو نشست فقط شناسهٔ کاربر را دارد و شناسهٔ نشست چیزی از کاربر نمی‌گوید، پس برچسب از قبل معلوم نیست:
/// زمان لغو هر کاربر نگه داشته می‌شود و هر مدخل آن کاربر که قبل از آن ساخته شده، کنار گذاشته و دوباره پرسیده می‌شود.</item>
/// <item>کش از نشست بیشتر عمر نمی‌کند: BackOfficeIdentity می‌گوید نشست چند ثانیهٔ دیگر تمام می‌شود
/// (<see cref="PanelAccess.SessionExpiresInSeconds"/>)؛ از آن لحظه مدخل کنار گذاشته و دوباره پرسیده می‌شود (جواب: 401).</item>
/// <item>idle timeout و خروجی که پیام لغوش نرسد حداکثر <see cref="BackOfficeIdentityAuthOptions.CacheSeconds"/> ثانیه دیرتر
/// دیده می‌شوند.</item>
/// </list>
/// </summary>
public sealed class PanelAccessCache(
    HybridCache cache,
    BackOfficeIdentityAccessClient client,
    IOptions<BackOfficeIdentityAuthOptions> options,
    TimeProvider clock)
{
    public const string KeyPrefix = "admin-panel:access:v1:";

    private readonly ConcurrentDictionary<Guid, DateTimeOffset> _revokedAt = new();

    public async Task<CachedAccess> GetAsync(string sessionId, string clientUserAgent, string? correlationId,
        CancellationToken ct)
    {
        var o = options.Value;
        var l2 = TimeSpan.FromSeconds(o.CacheSeconds);
        var entry = new HybridCacheEntryOptions { Expiration = l2, LocalCacheExpiration = Min(TimeSpan.FromSeconds(o.LocalCacheSeconds), l2) };
        var key = KeyOf(sessionId, clientUserAgent);

        var result = await GetOrResolveAsync(key, sessionId, clientUserAgent, correlationId, entry, ct);
        if (!IsRevoked(result) && !IsPastSessionEnd(result))
            return result;

        // ساخته‌شده پیش از لغو نشست‌های این کاربر، یا نشست به پایان عمرش رسیده: از L1 و L2 پاک کن و دوباره از
        // BackOfficeIdentity بپرس.
        await cache.RemoveAsync(key, ct);
        return await GetOrResolveAsync(key, sessionId, clientUserAgent, correlationId, entry, ct);
    }

    /// <summary>با پیام لغو نشست (یا خروج) صدا زده می‌شود.</summary>
    public ValueTask ForgetUserAsync(Guid userId, CancellationToken ct = default)
    {
        var now = clock.GetUtcNow();
        _revokedAt[userId] = now;

        // بعد از عمر L2 دیگر مدخل قدیمی‌ای نمانده که لازم باشد کنار گذاشته شود.
        var keep = TimeSpan.FromSeconds(options.Value.CacheSeconds) + TimeSpan.FromSeconds(5);
        foreach (var (user, at) in _revokedAt)
            if (now - at > keep)
                _revokedAt.TryRemove(user, out _);

        return ValueTask.CompletedTask;
    }

    private ValueTask<CachedAccess> GetOrResolveAsync(string key, string sessionId, string clientUserAgent,
        string? correlationId, HybridCacheEntryOptions entry, CancellationToken ct) =>
        cache.GetOrCreateAsync(
            key,
            (client, clock, sessionId, clientUserAgent, correlationId),
            static async (s, c) => (await s.client.ResolveAsync(s.sessionId, s.clientUserAgent, s.correlationId, c))
                with { CreatedAt = s.clock.GetUtcNow() },
            entry,
            null,
            ct);

    private bool IsRevoked(CachedAccess cached) =>
        cached.Access is { } access && _revokedAt.TryGetValue(access.UserId, out var at) && cached.CreatedAt <= at;

    private bool IsPastSessionEnd(CachedAccess cached) =>
        cached.Access is { SessionExpiresInSeconds: int seconds }
        && clock.GetUtcNow() >= cached.CreatedAt.AddSeconds(seconds);

    internal static string KeyOf(string sessionId, string clientUserAgent)
    {
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes($"{sessionId}\n{clientUserAgent}"));
        return KeyPrefix + Convert.ToHexStringLower(hash);
    }

    private static TimeSpan Min(TimeSpan a, TimeSpan b) => a < b ? a : b;
}
