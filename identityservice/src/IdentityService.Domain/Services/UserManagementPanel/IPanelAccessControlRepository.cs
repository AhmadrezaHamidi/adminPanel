using IdentityService.Domain.Entity;

namespace IdentityService.Domain.Services.UserManagementPanel;

/// <summary>
/// دسترسی مستقیم EF برای تب‌های «مدیریت کاربران» پنل ادمین
/// (مدیریت دسترسی‌ها / مجوزها / گروه‌ها / کاربران).
///
/// عمداً از <c>IRoleRepository</c> و <c>IPanelMenuRepository</c> موجود استفاده
/// نمی‌کند: آن‌ها Dapper + Stored Procedure هستند و فیلدهای جدید طرح (توضیحات،
/// تاریخ ایجاد، ایجادکننده، تفکیک نقش/گروه) در SPهایشان وجود ندارد. طبق تصمیم
/// «بدون SP جدید، مستقیم با EF»، این رپازیتوری همان جدول‌ها را با EF می‌خواند و
/// می‌نویسد. رپازیتوری‌های قدیمی دست‌نخورده باقی می‌مانند تا جریان‌های موجود نشکنند.
/// </summary>
public interface IPanelAccessControlRepository
{
    // ── تب ۱: مدیریت دسترسی‌ها (PanelMenu) ────────────────────────────────────
    Task<(List<PanelMenuEntity> Items, int Total)> SearchAccessesAsync(
        string? term, int page, int pageSize, CancellationToken cancellationToken);

    Task<PanelMenuEntity?> GetAccessAsync(int id, CancellationToken cancellationToken);

    Task<bool> AccessTitleExistsAsync(string title, int? exceptId, CancellationToken cancellationToken);

    Task<int> AddAccessAsync(PanelMenuEntity access, CancellationToken cancellationToken);

    Task<bool> UpdateAccessAsync(PanelMenuEntity access, CancellationToken cancellationToken);

    // ── تب ۲ و ۳: مجوزها (Kind=0) و گروه‌ها (Kind=1) — هر دو روی جدول Role ─────
    Task<(List<RoleEntity> Items, int Total)> SearchRolesAsync(
        int kind, string? term, int page, int pageSize, CancellationToken cancellationToken);

    Task<RoleEntity?> GetRoleAsync(int id, int kind, CancellationToken cancellationToken);

    Task<bool> RoleTitleExistsAsync(int kind, string title, int? exceptId, CancellationToken cancellationToken);

    Task<int> AddRoleAsync(RoleEntity role, List<int> menuIds, List<int> panelUserIds, CancellationToken cancellationToken);

    Task<bool> UpdateRoleAsync(RoleEntity role, List<int> menuIds, List<int> panelUserIds, CancellationToken cancellationToken);

    Task<List<int>> GetRoleMenuIdsAsync(int roleId, CancellationToken cancellationToken);

    Task<List<PanelUserEntity>> GetRoleUsersAsync(int roleId, CancellationToken cancellationToken);

    /// <summary>نگاشت نام کاربری → شناسه؛ برای فرم «افزودن کاربر/کاربران با پارامتر username».</summary>
    Task<List<PanelUserEntity>> GetPanelUsersByUserNamesAsync(List<string> userNames, CancellationToken cancellationToken);

    // ── تب ۴: مدیریت کاربران پنل ─────────────────────────────────────────────
    Task<(List<PanelUserEntity> Items, int Total)> SearchPanelUsersAsync(
        string? term, int page, int pageSize, CancellationToken cancellationToken);

    Task<PanelUserEntity?> GetPanelUserAsync(int id, CancellationToken cancellationToken);

    Task<bool> SetPanelUserActiveAsync(int id, bool isActive, CancellationToken cancellationToken);

    // ── تب ۴: تعریف و ویرایش کاربر (فرم «تعریف کاربر» سند، جدول ۶.۹) ─────────────

    /// <summary>کاربر همراه Person و نقش‌ها (برای جزئیات و فرم ویرایش).</summary>
    Task<PanelUserEntity?> GetPanelUserWithRolesAsync(int id, CancellationToken cancellationToken);

    Task<bool> PanelUserNameExistsAsync(string userName, CancellationToken cancellationToken);

    Task<bool> PanelUserCodeExistsAsync(string userCode, int? exceptId, CancellationToken cancellationToken);

    /// <summary>ایندکس UK_PanelUser_Email فقط بین کاربران فعال یکتاست؛ همین قاعده.</summary>
    Task<bool> PanelUserEmailExistsAsync(string email, int? exceptId, CancellationToken cancellationToken);

    /// <summary>نقش‌ها (Kind = نقش) با این شناسه‌ها؛ برای اعتبارسنجی نقش و دامنه.</summary>
    Task<List<RoleEntity>> GetRolesByIdsAsync(List<int> roleIds, CancellationToken cancellationToken);

    /// <summary>Person با این موبایل همراه PanelUser آن (اگر دارد).</summary>
    Task<PersonEntity?> GetPersonByMobileAsync(string mobileNumber, CancellationToken cancellationToken);

    Task<bool> MobileNumberExistsAsync(string mobileNumber, CancellationToken cancellationToken);

    /// <summary>
    /// ساخت کاربر در یک تراکنش: Person (اگر <paramref name="existingPersonId"/> خالی است) + PanelUser + PanelUserRole.
    /// خروجی شناسهٔ کاربر.
    /// </summary>
    Task<int> AddPanelUserAsync(PersonEntity? newPerson, int? existingPersonId, PanelUserEntity user, List<int> roleIds,
        CancellationToken cancellationToken);

    /// <summary>ویرایش مشخصات (نام روی Person، بقیه روی PanelUser)؛ newUserName خالی ← نام کاربری عوض نمی‌شود؛ کاربر نبود ← false.</summary>
    Task<bool> UpdatePanelUserProfileAsync(int id, string? firstName, string? lastName, string? userCode, string? branchCode,
        string? branchName, string email, string? newUserName, CancellationToken cancellationToken);

    /// <summary>جایگزینی کامل نقش‌های کاربر و شرکت او (دامنهٔ نقش شرکت)؛ کاربر نبود ← false.</summary>
    Task<bool> ReplacePanelUserRolesAsync(int id, List<int> roleIds, string? companyId, CancellationToken cancellationToken);

    Task<bool> SetPanelUserPasswordAsync(int id, string passwordHash, bool? mustChangePassword, CancellationToken cancellationToken);

    /// <summary>راز (رمزشده) و وضعیت TOTP کاربر؛ secret = null یعنی حذف (پنتست WSTG-AUTH-06).</summary>
    Task<bool> SetPanelUserTotpAsync(int id, string? encryptedSecret, bool enabled, CancellationToken cancellationToken);
}
