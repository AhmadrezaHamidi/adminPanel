using System.Linq;
using IdentityService.Domain.Authorization;

namespace IdentityService.Domain.Entity;

/// <summary>
/// رفتار دامنه‌ای نقش/گروه. مجوزهای نقش همان ردیف‌های RolePanelMenu هستند.
/// SetMenus فقط ردیف‌های کاتالوگ مجوز (PanelMenu با PermissionKey) را عوض می‌کند؛
/// منوهای فعلی پروژه که کلید ندارند روی نقش دست‌نخورده می‌مانند.
/// </summary>
public partial class RoleEntity
{
    public static RoleEntity Create(int kind, string title, string persianTitle, string? description,
        AccessScopeType allowedScopeType, int actorId, DateTime now) => new()
    {
        Kind = kind,
        Title = title.Trim(),
        PersianTitle = persianTitle.Trim(),
        Description = description,
        AllowedScopeType = allowedScopeType,
        IsActive = true,
        IsSystem = false,
        CreatedAt = now,
        CreatedByPanelUserId = actorId,
    };

    public void UpdateInfo(string title, string persianTitle, string? description)
    {
        Title = title.Trim();
        PersianTitle = persianTitle.Trim();
        Description = description;
    }

    public void ChangeAllowedScopeType(AccessScopeType scopeType)
    {
        if (scopeType == AllowedScopeType) return;
        if (IsSystem)
            throw new IdentityDomainException(IdentityDomainErrors.SystemRoleProtected, "دامنهٔ نقش سیستمی قابل تغییر نیست.");
        if (PanelUserRoles.Count > 0)
            throw new IdentityDomainException(IdentityDomainErrors.InvalidScope, "این نقش به کاربرانی داده شده؛ اول انتساب‌ها را بردار.");
        AllowedScopeType = scopeType;
    }

    /// <summary>RolePanelMenus با PanelMenu باید بارگذاری شده باشد.</summary>
    /// <returns>true اگر ماتریس این نقش عوض شد.</returns>
    public bool SetMenus(IReadOnlyCollection<PanelMenuEntity> menus)
    {
        foreach (var menu in menus)
            menu.EnsureGrantable();

        var target = menus.Select(m => m.Id).ToHashSet();
        var catalogRows = RolePanelMenus.Where(rm => rm.PanelMenu?.PermissionKey is not null).ToList();
        var current = catalogRows.Select(rm => rm.PanelMenuId).ToHashSet();

        var toRemove = catalogRows.Where(rm => !target.Contains(rm.PanelMenuId)).ToList();
        foreach (var rm in toRemove)
            RolePanelMenus.Remove(rm);

        var toAdd = menus.Where(m => !current.Contains(m.Id)).ToList();
        foreach (var menu in toAdd)
            RolePanelMenus.Add(new RolePanelMenuEntity { PanelMenuId = menu.Id, PanelMenu = menu });

        return toRemove.Count > 0 || toAdd.Count > 0;
    }

    public void Deactivate()
    {
        if (IsSystem)
            throw new IdentityDomainException(IdentityDomainErrors.SystemRoleProtected, "نقش سیستمی قابل غیرفعال‌سازی نیست.");
        IsActive = false;
    }

    public void Activate() => IsActive = true;

    public void EnsureAssignable()
    {
        if (!IsActive)
            throw new IdentityDomainException(IdentityDomainErrors.RoleInactive, $"نقش «{PersianTitle}» غیرفعال است.");
    }
}
