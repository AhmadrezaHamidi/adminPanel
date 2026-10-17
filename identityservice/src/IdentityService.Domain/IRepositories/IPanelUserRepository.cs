using IdentityService.Domain.Authorization;
using IdentityService.Domain.Entity;

namespace IdentityService.Domain.IRepositories;

// در پروژهٔ اصلی این interface خالی است (`IPanelUserRepository : IBaseRepository`)؛ متدهای زیر به آن اضافه می‌شوند.
public interface IPanelUserRepository : IBaseRepository
{
    // ── [RequirePermission] ─────────────────────────────────────────────

    /// <summary>کوئری سبک برای هر درخواست: فقط وضعیت و نسخهٔ دسترسی.</summary>
    Task<PanelUserAccessState?> GetAccessStateAsync(int panelUserId, CancellationToken cancellationToken);

    /// <summary>کاربر با نقش‌ها، مجوزهای نقش‌ها و overrideها (فقط‌خواندنی) — وقتی کش خالی است.</summary>
    Task<PanelUserEntity?> GetWithPermissionsAsync(int panelUserId, CancellationToken cancellationToken);

    // ── خواندن ───────────────────────────────────────────────────────────

    Task<PanelUserEntity?> GetByIdAsync(int panelUserId, CancellationToken cancellationToken);

    /// <summary>برای ویرایش (Tracked): همراه انتساب‌ها، نقش‌ها و overrideها.</summary>
    Task<PanelUserEntity?> GetForUpdateAsync(int panelUserId, CancellationToken cancellationToken);

    Task<PanelUserEntity?> GetByUserNameAsync(string userName, CancellationToken cancellationToken);

    Task<PagedResult<PanelUserListItem>> SearchAsync(PanelUserSearchFilter filter, CancellationToken cancellationToken);

    // ── یکتایی ───────────────────────────────────────────────────────────

    Task<bool> UserNameExistsAsync(string userName, int? excludeId, CancellationToken cancellationToken);

    Task<bool> UserCodeExistsAsync(string userCode, int? excludeId, CancellationToken cancellationToken);

    // ── ابطال نشست و حفاظت ───────────────────────────────────────────────

    /// <summary>شناسهٔ کاربرانی که این نقش (یا گروه) را در هر دامنه‌ای دارند.</summary>
    Task<IReadOnlyList<int>> GetUserIdsByRoleAsync(int roleId, CancellationToken cancellationToken);

    /// <summary>شناسهٔ کاربرانی که این مجوز را از هر مسیری (نقش یا override) دارند.</summary>
    Task<IReadOnlyList<int>> GetUserIdsByPermissionAsync(int permissionId, CancellationToken cancellationToken);

    /// <summary>PermissionVersion این کاربران را +۱ می‌کند؛ در همان تراکنش تغییر دسترسی صدا زده شود.</summary>
    Task<int> BumpPermissionVersionAsync(IReadOnlyCollection<int> panelUserIds, DateTime now, CancellationToken cancellationToken);

    /// <summary>تعداد کاربران فعال دارای این مجوز با دامنهٔ سراسری (حفاظت از آخرین ادمین).</summary>
    Task<int> CountActiveGlobalHoldersAsync(string permissionKey, int? excludeUserId, CancellationToken cancellationToken);

    // ── نوشتن ────────────────────────────────────────────────────────────

    Task AddAsync(PanelUserEntity user, CancellationToken cancellationToken);

    /// <summary>ثبت زمان آخرین ورود بدون بارگذاری Entity.</summary>
    Task TouchLastLoginAsync(int panelUserId, DateTime now, CancellationToken cancellationToken);
}

public sealed record PanelUserAccessState(int Id, string UserName, bool IsActive, int PermissionVersion);

public sealed record PanelUserSearchFilter(
    string? Term,
    int? RoleId,
    AccessScopeType? ScopeType,
    string? ScopeId,
    bool? IsActive,
    int Page,
    int PageSize);

public sealed record PanelUserListItem(
    int Id,
    string UserName,
    string? FullName,
    string? UserCode,
    bool IsActive,
    DateTime CreationTime,
    DateTime? LastLoginAt,
    IReadOnlyList<PanelUserRoleItem> Roles);

public sealed record PanelUserRoleItem(int RoleId, string RoleTitle, AccessScopeType ScopeType, string? ScopeId);

/// <summary>⚠ اگر پروژه از قبل PagedResult یا PaginatedList دارد، از همان استفاده کن و این را حذف کن.</summary>
public sealed record PagedResult<T>(IReadOnlyList<T> Items, int TotalCount, int Page, int PageSize);
