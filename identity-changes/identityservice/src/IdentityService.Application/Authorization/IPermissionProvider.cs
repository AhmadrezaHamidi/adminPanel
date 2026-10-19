using IdentityService.Domain.Authorization;

namespace IdentityService.Application.Authorization;

/// <summary>کاربر پنلِ درخواست جاری با مجوزهای مؤثرش.</summary>
public sealed record CurrentPanelUser(int Id, string UserName, EffectivePermissions Permissions);

/// <summary>
/// مجوز مؤثر کاربر، با کش کوتاه در حافظهٔ همین نمونه (PermissionProvider.CacheDuration).
/// تغییر دسترسی در همین نمونه فوری اثر می‌کند (Invalidate) و در نمونه‌های دیگر حداکثر بعد از همان مدت.
/// </summary>
public interface IPermissionProvider
{
    /// <summary>null یعنی کاربر وجود ندارد یا غیرفعال است.</summary>
    Task<CurrentPanelUser?> GetAsync(int panelUserId, CancellationToken cancellationToken);

    void Invalidate(IEnumerable<int> panelUserIds);
}

public interface ICurrentPanelUser
{
    /// <summary>فقط در endpointی که [RequirePermission] یا [RequirePanelSession] دارد پر است.</summary>
    CurrentPanelUser Value { get; }

    CurrentPanelUser? ValueOrNull { get; }
}

/// <summary>
/// نشست پنل در Redis: توکن ← کاربر و «نسل نشست» کاربر در لحظهٔ ورود.
/// RevokeAll نسل کاربر را عوض می‌کند و همهٔ نشست‌های قبلی‌اش در درخواست بعد رد می‌شوند
/// (خروج اجباری، بازنشانی و تغییر رمز، غیرفعال‌سازی). ستونی در دیتابیس لازم ندارد.
/// </summary>
public interface IPanelSessionStore
{
    void Save(string token, int panelUserId);

    /// <summary>null یعنی این توکن نشست پنل ندارد (یا منقضی/باطل شده).</summary>
    PanelSession? Get(string token);

    void Revoke(string token);

    void RevokeAll(int panelUserId);
}

public sealed record PanelSession(int PanelUserId);

public interface ILoginAttemptLimiter
{
    bool IsLocked(string userName);

    void RegisterFailure(string userName);

    void Reset(string userName);
}
