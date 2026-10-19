using IdentityService.Application.Authorization;
using IdentityService.Domain.Authorization;
using IdentityService.Domain.Entity;
using IdentityService.Domain.IRepositories;

namespace IdentityService.Application.Common;

/// <summary>
/// حفاظت از آخرین ادمین: بعد از تغییر باید حداقل یک کاربر فعال دیگر مجوز سراسری
/// «انتساب نقش» (admin.users.assign) داشته باشد؛ وگرنه هیچ‌کس نمی‌تواند دسترسی بدهد.
/// </summary>
public sealed class LastAdminGuard(IPanelUserRepository users)
{
    public const string GuardKey = AdminPermissionKeys.UsersAssign;

    public static bool HoldsGlobally(PanelUserEntity user) =>
        user.IsActive && EffectivePermissions.Build(user).Can(GuardKey, ResourceScope.None);

    /// <summary>true یعنی این تغییر آخرین ادمین را از بین می‌برد و باید رد شود.</summary>
    public async Task<bool> WouldRemoveLastAdminAsync(int userId, bool heldBefore, bool holdsAfter, CancellationToken ct)
    {
        if (!heldBefore || holdsAfter) return false;
        return await users.CountActiveGlobalHoldersAsync(GuardKey, userId, ct) == 0;
    }

    /// <summary>true یعنی اگر این نقش دیگر مجوز سراسری «انتساب نقش» ندهد (غیرفعال‌شدن یا برداشتن مجوز)، هیچ ادمینی نمی‌ماند.</summary>
    public async Task<bool> WouldRemoveLastAdminViaRoleAsync(int roleId, CancellationToken ct) =>
        await users.CountActiveGlobalHoldersAsync(GuardKey, null, ct, withoutRoleId: roleId) == 0;

    /// <summary>
    /// ردیف‌های کاتالوگ که غیرفعال‌شدنشان پنل را قفل می‌کند: بدون «انتساب نقش» کسی دسترسی نمی‌دهد و
    /// بدون «ویرایش کاتالوگ» کسی آن ردیف را دوباره فعال نمی‌کند.
    /// </summary>
    public static readonly IReadOnlySet<string> CatalogProtectedKeys =
        new HashSet<string>(StringComparer.OrdinalIgnoreCase) { GuardKey, AdminPermissionKeys.PermissionsWrite };

    public const string Message = "این تغییر آخرین مدیر دارای مجوز «انتساب نقش» را حذف می‌کند و مجاز نیست.";

    public const string CatalogMessage = "این مجوز برای مدیریت پنل لازم است و غیرفعال نمی‌شود.";
}

/// <summary>
/// اثر تغییر دسترسی روی کاربران (سند، معیار پذیرش دسترسی ۶): کش مجوزشان پاک می‌شود و از سامانه خارج می‌شوند
/// تا با دسترسی جدید وارد شوند. کاربر جاری (خود تغییردهنده) خارج نمی‌شود؛ کش او پاک می‌شود.
/// </summary>
public sealed class AccessChangeNotifier(IPermissionProvider permissionProvider, IPanelSessionStore sessions, ICurrentPanelUser currentUser)
{
    public void Changed(IEnumerable<int> panelUserIds)
    {
        var ids = panelUserIds.Distinct().ToList();
        permissionProvider.Invalidate(ids);
        var actorId = currentUser.ValueOrNull?.Id;
        foreach (var id in ids.Where(id => id != actorId))
            sessions.RevokeAll(id);
    }
}
