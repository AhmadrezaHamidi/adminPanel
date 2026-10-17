using System.Linq;
using IdentityService.Domain.Authorization;

namespace IdentityService.Domain.Entity;

/// <summary>
/// رفتار دامنه‌ای نقش، در فایل partial جدا تا scaffold دوباره آن را پاک نکند.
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

    public void UpdateInfo(string title, string persianTitle, string? description, int actorId, DateTime now)
    {
        Title = title.Trim();
        PersianTitle = persianTitle.Trim();
        Description = description;
        Touch(actorId, now);
    }

    /// <summary>
    /// تغییر دامنهٔ مجاز. برای نقش سیستمی، یا وقتی انتساب فعالی دارد، ممنوع است.
    /// </summary>
    public void ChangeAllowedScopeType(AccessScopeType scopeType, int actorId, DateTime now)
    {
        if (IsSystem)
            throw new IdentityDomainException(IdentityDomainErrors.SystemRoleProtected, "دامنهٔ نقش سیستمی قابل تغییر نیست.");
        if (scopeType != AllowedScopeType && PanelUserRoles.Count > 0)
            throw new IdentityDomainException(IdentityDomainErrors.InvalidScope, "این نقش به کاربرانی داده شده؛ اول انتساب‌ها را بردار.");

        AllowedScopeType = scopeType;
        Touch(actorId, now);
    }

    /// <summary>
    /// جایگزینی کامل مجوزهای نقش (چک‌باکس‌ها).
    /// خروجی true یعنی چیزی عوض شد و فراخواننده باید PermissionVersion همهٔ کاربران این نقش را بالا ببرد.
    /// </summary>
    public bool SetPermissions(IReadOnlyCollection<PermissionEntity> permissions, int actorId, DateTime now)
    {
        var inactive = permissions.FirstOrDefault(p => !p.IsActive);
        if (inactive is not null)
            throw new IdentityDomainException(IdentityDomainErrors.PermissionInactive, $"مجوز «{inactive.Key}» غیرفعال است.");

        var target = permissions.Select(p => p.Id).ToHashSet();
        var current = RolePermissions.Select(rp => rp.PermissionId).ToHashSet();

        var toRemove = RolePermissions.Where(rp => !target.Contains(rp.PermissionId)).ToList();
        foreach (var rp in toRemove)
            RolePermissions.Remove(rp);

        foreach (var id in target.Where(id => !current.Contains(id)))
            RolePermissions.Add(new RolePermissionEntity
            {
                PermissionId = id,
                CreatedAt = now,
                CreatedByPanelUserId = actorId,
            });

        var changed = toRemove.Count > 0 || target.Count != current.Count - toRemove.Count;
        if (changed)
            Touch(actorId, now);
        return changed;
    }

    /// <summary>فراخواننده باید PermissionVersion همهٔ کاربران این نقش را بالا ببرد.</summary>
    public void Deactivate(int actorId, DateTime now)
    {
        if (IsSystem)
            throw new IdentityDomainException(IdentityDomainErrors.SystemRoleProtected, "نقش سیستمی قابل غیرفعال‌سازی نیست.");
        IsActive = false;
        Touch(actorId, now);
    }

    public void Activate(int actorId, DateTime now)
    {
        IsActive = true;
        Touch(actorId, now);
    }

    /// <summary>آیا این نقش می‌تواند با این دامنه به کاربر داده شود؟</summary>
    public void EnsureAssignableWith(AccessScope scope)
    {
        if (!IsActive)
            throw new IdentityDomainException(IdentityDomainErrors.RoleInactive, $"نقش «{PersianTitle}» غیرفعال است.");
        if (scope.Type != AllowedScopeType)
            throw new IdentityDomainException(IdentityDomainErrors.ScopeNotAllowedForRole,
                $"نقش «{PersianTitle}» فقط با دامنهٔ {AllowedScopeType} قابل انتساب است.");
    }

    private void Touch(int actorId, DateTime now)
    {
        UpdatedAt = now;
        UpdatedByPanelUserId = actorId;
    }
}
