using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Caching.Hybrid;
using Microsoft.Extensions.Options;

namespace OmidBank.AdminPanel.Client;

/// <summary>
/// کش دو لایه (HybridCache): L1 در حافظهٔ همین نمونه، L2 در Redis و مشترک بین همهٔ نمونه‌ها.
/// <list type="bullet">
/// <item>کلید = SHA-256 توکن و User-Agent؛ خود توکن هرگز در Redis نوشته نمی‌شود.</item>
/// <item>چند درخواست هم‌زمان با یک توکن فقط یک بار AdminPanel را صدا می‌زنند (stampede protection).</item>
/// <item>«رد شد» هم کش می‌شود: نشست بسته‌شده دوباره باز نمی‌شود.</item>
/// <item>خطای AdminPanel کش نمی‌شود؛ درخواست بعدی دوباره امتحان می‌کند.</item>
/// <item>هر مدخل برچسب «panel-user:{id}» دارد تا با پیام لغو نشست، همهٔ مدخل‌های آن کاربر پاک شوند.</item>
/// </list>
/// </summary>
public sealed class PanelAccessCache(
    HybridCache cache,
    AdminPanelAccessClient client,
    IOptions<AdminPanelAuthOptions> options,
    TimeProvider clock)
{
    public const string KeyPrefix = "admin-panel:access:v1:";

    public static string UserTag(Guid userId) => $"panel-user:{userId:N}";

    public async Task<CachedAccess> GetAsync(string token, ValidToken valid, string clientUserAgent,
        string? correlationId, CancellationToken ct)
    {
        var o = options.Value;

        // بیش از عمر باقی‌ماندهٔ توکن کش نکن.
        var left = valid.ExpiresAtUtc - clock.GetUtcNow().UtcDateTime;
        var l2 = Min(TimeSpan.FromSeconds(o.CacheSeconds), left);
        var l1 = Min(TimeSpan.FromSeconds(o.LocalCacheSeconds), l2);
        if (l1 <= TimeSpan.Zero)
            return CachedAccess.Denied;

        return await cache.GetOrCreateAsync(
            KeyOf(token, clientUserAgent),
            (client, token, clientUserAgent, correlationId),
            static (s, c) => new ValueTask<CachedAccess>(s.client.ResolveAsync(s.token, s.clientUserAgent, s.correlationId, c)),
            new HybridCacheEntryOptions { Expiration = l2, LocalCacheExpiration = l1 },
            [UserTag(valid.UserId)],
            ct);
    }

    /// <summary>با پیام لغو نشست (یا خروج) صدا زده می‌شود.</summary>
    public ValueTask ForgetUserAsync(Guid userId, CancellationToken ct = default) =>
        cache.RemoveByTagAsync(UserTag(userId), ct);

    internal static string KeyOf(string token, string clientUserAgent)
    {
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes($"{token}\n{clientUserAgent}"));
        return KeyPrefix + Convert.ToHexStringLower(hash);
    }

    private static TimeSpan Min(TimeSpan a, TimeSpan b) => a < b ? a : b;
}
