using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using IdentityService.Domain.Authorization;
using IdentityService.Domain.IRepositories;
using Microsoft.AspNetCore.Http;
using OmidBank.Common.Cache;
using static OmidBank.Common.Enums;

namespace IdentityService.Application.Authorization;

/// <summary>
/// هر درخواست:
///   ۱. یک کوئری سبک: IsActive + PermissionVersion با کلید اصلی.
///   ۲. مجوزها از Redis با کلید نسخه‌دار panel:perm:{userId}:v{version}؛ با تغییر نسخه، کش قدیمی خودبه‌خود بی‌اثر است.
///   ۳. اگر در Redis نبود، از دیتابیس ساخته و کش می‌شود.
/// </summary>
public sealed class PermissionProvider(IPanelUserRepository panelUserRepository, IRedisCacheManager cache) : IPermissionProvider
{
    private static string CacheKey(int userId, int version) => $"panel:perm:{userId}:v{version}";

    public async Task<CurrentPanelUser?> GetAsync(int panelUserId, CancellationToken cancellationToken)
    {
        var state = await panelUserRepository.GetAccessStateAsync(panelUserId, cancellationToken);
        if (state is null || !state.IsActive)
            return null;

        var key = CacheKey(panelUserId, state.PermissionVersion);

        var cached = cache.Read(key);
        if (!string.IsNullOrEmpty(cached))
        {
            var snapshot = JsonSerializer.Deserialize<EffectivePermissionsSnapshot>(cached);
            if (snapshot is not null && snapshot.PermissionVersion == state.PermissionVersion)
                return new CurrentPanelUser(panelUserId, state.UserName, EffectivePermissions.FromSnapshot(snapshot));
        }

        var user = await panelUserRepository.GetWithPermissionsAsync(panelUserId, cancellationToken);
        if (user is null || !user.IsActive)
            return null;

        var permissions = EffectivePermissions.Build(user);

        // ⚠ ECacheTime را با enum پروژه تطبیق بده؛ کلید نسخه‌دار است، پس TTL فقط برای پاک‌سازی حافظه است.
        cache.Write(key, JsonSerializer.Serialize(permissions.ToSnapshot()), ECacheTime.OneDay);

        return new CurrentPanelUser(panelUserId, user.UserName, permissions);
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

/// <summary>نشست‌ها در Redis با کلید هش‌شدهٔ توکن (خود JWT کلید نمی‌شود).</summary>
public sealed class RedisPanelSessionStore(IRedisCacheManager cache) : IPanelSessionStore
{
    private static string Key(string token) =>
        "panel:session:" + Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));

    // ⚠ ECacheTime باید برابر یا بیشتر از عمر توکن باشد (الان یک روز).
    public void Save(string token, int panelUserId, int permissionVersion) =>
        cache.Write(Key(token), $"{panelUserId}:{permissionVersion}", ECacheTime.OneDay);

    private const string RevokedMarker = "revoked";

    public PanelSession? Get(string token)
    {
        var value = cache.Read(Key(token));
        if (string.IsNullOrEmpty(value)) return null;
        if (value == RevokedMarker) return new PanelSession(0, 0, Revoked: true);
        var parts = value.Split(':');
        return parts.Length == 2 && int.TryParse(parts[0], out var id) && int.TryParse(parts[1], out var version)
            ? new PanelSession(id, version)
            : null;
    }

    // ⚠ ECacheTime باید برابر یا بیشتر از عمر توکن باشد تا علامت قبل از انقضای توکن پاک نشود.
    public void Revoke(string token) => cache.Write(Key(token), RevokedMarker, ECacheTime.OneDay);
}

/// <summary>
/// قفل موقت بعد از MaxFailures تلاش ناموفق. ⚠ عدد و مدت قفل منتظر تصمیم است (فعلاً ۵ بار، ECacheTime.OneHour).
/// شمارش اتمیک نیست؛ برای این کاربرد کافی است.
/// </summary>
public sealed class RedisLoginAttemptLimiter(IRedisCacheManager cache) : ILoginAttemptLimiter
{
    public const int MaxFailures = 5;

    private static string Key(string userName) => "panel:login:fail:" + userName.Trim().ToLowerInvariant();

    public bool IsLocked(string userName) =>
        int.TryParse(cache.Read(Key(userName)), out var count) && count >= MaxFailures;

    public void RegisterFailure(string userName)
    {
        var count = int.TryParse(cache.Read(Key(userName)), out var c) ? c : 0;
        cache.Write(Key(userName), (count + 1).ToString(), ECacheTime.OneHour);
    }

    public void Reset(string userName) => cache.Remove(Key(userName));
}
