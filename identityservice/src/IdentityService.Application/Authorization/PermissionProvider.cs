using System.Security.Cryptography;
using System.Text;
using IdentityService.Domain.Authorization;
using IdentityService.Domain.IRepositories;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Caching.Memory;
using OmidBank.Common.Cache;
using static OmidBank.Common.Enums;

namespace IdentityService.Application.Authorization;

/// <summary>
/// مجوز مؤثر از دیتابیس (PanelUserRole ← RolePanelMenu ← PanelMenu، و PanelUserMenu)،
/// با کش ۳۰ ثانیه‌ای در حافظه. تأخیر حداکثر یک دقیقه برای اثر تغییر دسترسی قابل‌قبول است (تصمیم کسب‌وکار).
/// </summary>
public sealed class PermissionProvider(IPanelUserRepository panelUserRepository, IMemoryCache cache) : IPermissionProvider
{
    public static readonly TimeSpan CacheDuration = TimeSpan.FromSeconds(30);

    private static string CacheKey(int userId) => $"panel:perm:{userId}";

    public async Task<CurrentPanelUser?> GetAsync(int panelUserId, CancellationToken cancellationToken)
    {
        if (cache.TryGetValue(CacheKey(panelUserId), out CurrentPanelUser? cached))
            return cached;

        var user = await panelUserRepository.GetWithPermissionsAsync(panelUserId, cancellationToken);
        var current = user is { IsActive: true }
            ? new CurrentPanelUser(user.Id, user.UserName, EffectivePermissions.Build(user))
            : null;
        cache.Set(CacheKey(panelUserId), current, CacheDuration);
        return current;
    }

    public void Invalidate(IEnumerable<int> panelUserIds)
    {
        foreach (var id in panelUserIds.Distinct())
            cache.Remove(CacheKey(id));
    }
}

public sealed class CurrentPanelUserAccessor(IHttpContextAccessor httpContextAccessor) : ICurrentPanelUser
{
    public const string HttpContextKey = "__CurrentPanelUser";

    public CurrentPanelUser? ValueOrNull =>
        httpContextAccessor.HttpContext?.Items[HttpContextKey] as CurrentPanelUser;

    public CurrentPanelUser Value =>
        ValueOrNull ?? throw new InvalidOperationException(
            "Endpoint باید [RequirePermission] یا [RequirePanelSession] داشته باشد تا کاربر جاری بارگذاری شود.");
}

/// <summary>
/// نشست پنل در Redis (همان IRedisCacheManager پروژه):
///   panel:session:{sha256(token)} = "{userId}:{generation}"
///   panel:session-gen:{userId}    = نسل فعلی نشست‌های کاربر (خالی = "0")
/// اگر Redis پاک شود هر دو کلید با هم از بین می‌روند و کاربر دوباره وارد می‌شود (بسته، نه باز).
/// </summary>
public sealed class RedisPanelSessionStore(IRedisCacheManager cache) : IPanelSessionStore
{
    private const string RevokedMarker = "revoked";

    private static string Key(string token) =>
        "panel:session:" + Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));

    private static string GenerationKey(int userId) => $"panel:session-gen:{userId}";

    private string Generation(int userId)
    {
        var value = cache.Read(GenerationKey(userId));
        return string.IsNullOrEmpty(value) ? "0" : value;
    }

    public void Save(string token, int panelUserId)
    {
        var generation = Generation(panelUserId);
        // کلید نسل باید از هر نشستی که با آن ساخته می‌شود بیشتر عمر کند
        if (generation != "0")
            cache.Write(GenerationKey(panelUserId), generation, ECacheTime.OneDay);
        cache.Write(Key(token), $"{panelUserId}:{generation}", ECacheTime.OneDay);
    }

    public PanelSession? Get(string token)
    {
        var value = cache.Read(Key(token));
        if (string.IsNullOrEmpty(value) || value == RevokedMarker) return null;

        var separator = value.IndexOf(':');
        if (separator <= 0 || !int.TryParse(value[..separator], out var userId)) return null;

        return value[(separator + 1)..] == Generation(userId) ? new PanelSession(userId) : null;
    }

    public void Revoke(string token) => cache.Write(Key(token), RevokedMarker, ECacheTime.OneDay);

    public void RevokeAll(int panelUserId) =>
        cache.Write(GenerationKey(panelUserId), Guid.NewGuid().ToString("N"), ECacheTime.OneDay);
}

public sealed class RedisLoginAttemptLimiter(IRedisCacheManager cache) : ILoginAttemptLimiter
{
    public const int MaxFailures = 5;

    private static string Key(string userName) => "panel:login:fail:" + userName.Trim().ToLowerInvariant();

    public bool IsLocked(string userName) =>
        int.TryParse(cache.Read(Key(userName)), out var count) && count >= MaxFailures;

    public void RegisterFailure(string userName)
    {
        var count = int.TryParse(cache.Read(Key(userName)), out var c) ? c : 0;
        cache.Write(Key(userName), (count + 1).ToString(), ECacheTime.AnHour);
    }

    public void Reset(string userName) => cache.Remove(Key(userName));
}
