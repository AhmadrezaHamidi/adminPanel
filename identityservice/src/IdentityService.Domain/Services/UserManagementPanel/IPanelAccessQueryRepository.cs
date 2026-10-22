using IdentityService.Domain.Entity;

namespace IdentityService.Domain.Services.UserManagementPanel;

/// <summary>
/// خواندن دسترسی کاربر پنل و باطل کردن نشست‌ها، برای Admin.Api
/// (PanelAccessProvider و LogoutAffectedPanelUsersAttribute) — بدون جدول جدید:
///   کلیدها = PanelMenu.ActionName ردیف‌های فعالِ نقش‌های فعال (PanelUserRole ← Role ← RolePanelMenu ← PanelMenu)
///   دامنه  = Role.AllowedScopeType با PanelUser.BranchCode / PanelUser.CompanyId
/// </summary>
public interface IPanelAccessQueryRepository
{
    /// <summary>کاربر فعال پنل همراه Person (برای نام کامل)؛ غیرفعال یا ناموجود ← null.</summary>
    Task<PanelUserEntity?> GetActivePanelUserAsync(int panelUserId, CancellationToken cancellationToken);

    /// <summary>نقش‌های فعال کاربر با نوع دامنهٔ هر نقش.</summary>
    Task<List<(int RoleId, byte AllowedScopeType)>> GetActiveRoleScopesAsync(int panelUserId, CancellationToken cancellationToken);

    /// <summary>
    /// کلیدهای مجوز هر نقش: ActionName ردیف‌های فعال PanelMenu با پیشوند facility. یا admin. (بدون تکرار).
    /// به تفکیک نقش، تا دامنه فقط از نقش‌هایی حساب شود که واقعاً کلید پنل می‌دهند.
    /// </summary>
    Task<List<(int RoleId, string Key)>> GetActiveRoleKeysAsync(List<int> roleIds, CancellationToken cancellationToken);

    /// <summary>کاربرانی که این نقش (یا گروه) را دارند.</summary>
    Task<List<int>> GetPanelUserIdsByRoleAsync(int roleId, CancellationToken cancellationToken);

    /// <summary>کاربرانی که از راه یکی از نقش‌هایشان این ردیف PanelMenu را دارند.</summary>
    Task<List<int>> GetPanelUserIdsByMenuAsync(int panelMenuId, CancellationToken cancellationToken);

    /// <summary>توکن ActiveTokenهای فعال این کاربران (از راه Person.MobileNumber؛ ActiveToken ستون کاربر ندارد).</summary>
    Task<List<string>> GetActiveTokensAsync(List<int> panelUserIds, CancellationToken cancellationToken);

    /// <summary>ActiveTokenهای فعال این کاربران را غیرفعال می‌کند؛ تعداد ردیف‌های تغییرکرده.</summary>
    Task<int> DeactivateActiveTokensAsync(List<int> panelUserIds, CancellationToken cancellationToken);
}
