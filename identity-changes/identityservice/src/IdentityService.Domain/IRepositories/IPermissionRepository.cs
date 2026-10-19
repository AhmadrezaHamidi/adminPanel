using IdentityService.Domain.Entity;

namespace IdentityService.Domain.IRepositories;

/// <summary>کاتالوگ مجوز = ردیف‌های PanelMenu که PermissionKey دارند.</summary>
public interface IPermissionRepository
{
    Task<PanelMenuEntity?> GetForUpdateAsync(int panelMenuId, CancellationToken cancellationToken);

    /// <summary>فقط ردیف‌های کاتالوگ (با PermissionKey)؛ شناسه‌ای که کلید ندارد برنمی‌گردد.</summary>
    Task<IReadOnlyList<PanelMenuEntity>> GetByIdsAsync(IReadOnlyCollection<int> panelMenuIds, CancellationToken cancellationToken);
}
