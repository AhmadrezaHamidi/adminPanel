using IdentityService.Domain.Authorization;

namespace IdentityService.Application.Authorization;

/// <summary>کاربر پنل جاری و مجوزهای مؤثرش.</summary>
public sealed record CurrentPanelUser(int Id, string UserName, EffectivePermissions Permissions);

public interface IPermissionProvider
{
    /// <summary>
    /// مجوزهای مؤثر کاربر. اگر کاربر وجود ندارد یا غیرفعال است null برمی‌گرداند.
    /// همیشه با آخرین PermissionVersion دیتابیس سنجیده می‌شود، پس تغییر دسترسی فوراً اثر دارد.
    /// </summary>
    Task<CurrentPanelUser?> GetAsync(int panelUserId, CancellationToken cancellationToken);
}

/// <summary>دسترسی Handlerها به کاربر جاری که فیلتر [RequirePermission] / [RequirePanelSession] بارگذاری کرده.</summary>
public interface ICurrentPanelUser
{
    /// <summary>اگر Endpoint بدون فیلتر صدا زده شده باشد، خطا می‌دهد.</summary>
    CurrentPanelUser Value { get; }

    /// <summary>بدون خطا؛ برای جاهایی مثل لاگ امنیتی که ممکن است کاربر جاری نداشته باشند.</summary>
    CurrentPanelUser? ValueOrNull { get; }
}

/// <summary>
/// نسخهٔ دسترسی هر نشست (توکن) هنگام ورود. اگر نسخهٔ فعلی کاربر بزرگ‌تر باشد، نشست باطل است (معیار پذیرش ۶).
/// </summary>
public interface IPanelSessionStore
{
    void Save(string token, int panelUserId, int permissionVersion);

    /// <summary>null یعنی نشست در این سیستم ثبت نشده (توکن‌های قبل از استقرار).</summary>
    PanelSession? Get(string token);

    /// <summary>
    /// خروج: نشست حذف نمی‌شود بلکه «باطل» علامت می‌خورد؛ وگرنه توکن مثل توکن ثبت‌نشده دوباره مجاز می‌شد.
    /// </summary>
    void Revoke(string token);
}

/// <param name="Revoked">true یعنی کاربر با این توکن خارج شده است.</param>
public sealed record PanelSession(int PanelUserId, int PermissionVersion, bool Revoked = false);

/// <summary>شمارش تلاش ناموفق ورود و قفل موقت.</summary>
public interface ILoginAttemptLimiter
{
    bool IsLocked(string userName);
    void RegisterFailure(string userName);
    void Reset(string userName);
}
