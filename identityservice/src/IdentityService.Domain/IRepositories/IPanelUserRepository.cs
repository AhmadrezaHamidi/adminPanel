using IdentityService.Domain.Entity;

namespace IdentityService.Domain.IRepositories;

public interface IPanelUserRepository : IBaseRepository
{
    // ── [AdminPanel] ─────────────────────────────────────────────────────

    /// <summary>کاربر با نقش‌ها، ماتریس نقش‌ها و دسترسی‌های جدایش (بدون tracking) برای محاسبهٔ مجوز.</summary>
    Task<PanelUserEntity?> GetWithPermissionsAsync(int panelUserId, CancellationToken cancellationToken);

    /// <summary>همان، با tracking برای ویرایش.</summary>
    Task<PanelUserEntity?> GetForUpdateAsync(int panelUserId, CancellationToken cancellationToken);

    Task<bool> UserNameExistsAsync(string userName, int? excludeId, CancellationToken cancellationToken);

    Task<bool> UserCodeExistsAsync(string userCode, int? excludeId, CancellationToken cancellationToken);

    /// <summary>کاربرانی که این نقش را دارند (برای پاک کردن کش مجوزشان).</summary>
    Task<IReadOnlyList<int>> GetUserIdsByRoleAsync(int roleId, CancellationToken cancellationToken);

    /// <summary>کاربرانی که این ردیف PanelMenu از نقش یا دسترسی جدا به آن‌ها رسیده.</summary>
    Task<IReadOnlyList<int>> GetUserIdsByMenuAsync(int panelMenuId, CancellationToken cancellationToken);

    /// <summary>کاربران فعال دیگری که این کلید را در دامنهٔ سراسری دارند (حفاظت از آخرین ادمین).</summary>
    Task<int> CountActiveGlobalHoldersAsync(string permissionKey, int? excludeUserId, CancellationToken cancellationToken,
        int? withoutRoleId = null);

    Task AddAsync(PanelUserEntity user, CancellationToken cancellationToken);
}
