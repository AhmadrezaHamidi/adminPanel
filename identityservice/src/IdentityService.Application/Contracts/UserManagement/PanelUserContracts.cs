using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using IdentityService.Domain.Authorization;
using IdentityService.Domain.Entity;
using OmidBank.Common.Base.Shared;
using OmidBank.Common.Interface;

namespace IdentityService.Application.Contracts.UserManagement;

// ── تب ۴: کاربران پنل ──────────────────────────────────────────────────────
// قواعد فیلدها طبق جدول ۶.۹ سند.

public sealed record SearchPanelUsersQuery : PagedQuery<BaseMessageResponse<PagedResponse<PanelUserListItemDto>>>
{
    public int? RoleId { get; init; }

    /// <summary>0 سراسری، 1 شعبه، 2 شرکت</summary>
    public AccessScopeType? ScopeType { get; init; }

    /// <summary>کد شعبه یا شناسهٔ شرکت</summary>
    [StringLength(50)]
    public string? ScopeId { get; init; }

    public bool? IsActive { get; init; }
}

public sealed record GetPanelUserQuery(int Id) : BaseQuery<BaseMessageResponse<PanelUserDetailsDto>>;

/// <summary>ساخت کاربر پنل (جدول ۶.۹).</summary>
public sealed record CreatePanelUserCommand : BaseQuery<BaseMessageResponse<PanelUserDetailsDto>>
{
    /// <summary>نام کاربری: ۴ تا ۳۰ حرف/عدد لاتین، بدون فاصله، یکتا</summary>
    [Required, StringLength(30, MinimumLength = 4)]
    [RegularExpression(@"^[a-zA-Z0-9_.-]+$", ErrorMessage = "نام کاربری فقط حروف و اعداد لاتین و _ . -")]
    public string UserName { get; init; } = null!;

    /// <summary>رمز عبور: ۸ تا ۵۰ کاراکتر، حرف بزرگ، کوچک، عدد و نماد</summary>
    [Required, StringLength(50, MinimumLength = 8)]
    [RegularExpression(@"^(?=.*[a-z])(?=.*[A-Z])(?=.*\d)(?=.*[^a-zA-Z\d]).+$",
        ErrorMessage = "رمز باید حرف بزرگ، حرف کوچک، عدد و نماد داشته باشد")]
    public string Password { get; init; } = null!;

    /// <summary>نام و نام خانوادگی: ۳ تا ۶۰ حرف فارسی</summary>
    [Required, StringLength(60, MinimumLength = 3)]
    [RegularExpression(@"^[آ-غف-يپچژکگی‌\s]+$",
        ErrorMessage = "فقط حروف فارسی")]
    public string FullName { get; init; } = null!;

    /// <summary>کد پرسنلی/کاربری: ۳ تا ۲۰ حرف/عدد لاتین، یکتا</summary>
    [Required, StringLength(20, MinimumLength = 3)]
    [RegularExpression(@"^[a-zA-Z0-9]+$")]
    public string UserCode { get; init; } = null!;

    /// <summary>کد شعبهٔ کاربر: ۲ تا ۵۰ حرف/عدد (جدول ورودی‌ها، فیلد ۲۵۷)</summary>
    [Required, StringLength(50, MinimumLength = 2)]
    [RegularExpression(@"^[a-zA-Z0-9۰-۹]+$", ErrorMessage = "کد شعبه فقط حرف و عدد")]
    public string BranchCode { get; init; } = null!;

    /// <summary>نام شعبهٔ کاربر: ۲ تا ۱۰۰ حرف (مثلاً «شعبه بازار تهران»)</summary>
    [Required, StringLength(100, MinimumLength = 2)]
    public string BranchName { get; init; } = null!;

    [EmailAddress, StringLength(256)]
    public string? Email { get; init; }

    /// <summary>نقش‌ها و دامنهٔ هرکدام (حداقل یکی)</summary>
    [Required, MinLength(1)]
    public IReadOnlyList<RoleAssignmentInput> Assignments { get; init; } = [];
}

/// <summary>ویرایش اطلاعات پایهٔ کاربر (نقش‌ها و رمز جدا).</summary>
public sealed record UpdatePanelUserCommand : BaseQuery<BaseMessageResponse<PanelUserDetailsDto>>
{
    [JsonIgnore] public int Id { get; init; }

    [Required, StringLength(60, MinimumLength = 3)]
    [RegularExpression(@"^[آ-غف-يپچژکگی‌\s]+$")]
    public string FullName { get; init; } = null!;

    [Required, StringLength(20, MinimumLength = 3)]
    [RegularExpression(@"^[a-zA-Z0-9]+$")]
    public string UserCode { get; init; } = null!;

    /// <summary>کد شعبهٔ کاربر: ۲ تا ۵۰ حرف/عدد (جدول ورودی‌ها، فیلد ۲۵۷)</summary>
    [Required, StringLength(50, MinimumLength = 2)]
    [RegularExpression(@"^[a-zA-Z0-9۰-۹]+$", ErrorMessage = "کد شعبه فقط حرف و عدد")]
    public string BranchCode { get; init; } = null!;

    /// <summary>نام شعبهٔ کاربر: ۲ تا ۱۰۰ حرف (مثلاً «شعبه بازار تهران»)</summary>
    [Required, StringLength(100, MinimumLength = 2)]
    public string BranchName { get; init; } = null!;

    [EmailAddress, StringLength(256)]
    public string? Email { get; init; }

    [Required]
    public string RowVersion { get; init; } = null!;
}

/// <summary>فعال/غیرفعال کردن کاربر. غیرفعال‌سازی، کاربر را فوراً خارج می‌کند.</summary>
public sealed record SetPanelUserActiveCommand : BaseQuery<BaseMessageResponse<bool>>
{
    [JsonIgnore] public int Id { get; init; }

    public bool IsActive { get; init; }
}

/// <summary>یک انتساب نقش + دامنه.</summary>
public sealed record RoleAssignmentInput
{
    [Required, Range(1, int.MaxValue)]
    public int RoleId { get; init; }

    [Required]
    public ScopeInput Scope { get; init; } = null!;
}

/// <summary>جایگزینی کامل نقش‌ها و دامنه‌های کاربر. کاربر فوراً خارج می‌شود.</summary>
public sealed record UpdatePanelUserAssignmentsCommand : BaseQuery<BaseMessageResponse<PanelUserDetailsDto>>
{
    [JsonIgnore] public int Id { get; init; }

    [Required, MinLength(1)]
    public IReadOnlyList<RoleAssignmentInput> Assignments { get; init; } = [];

    [Required]
    public string RowVersion { get; init; } = null!;
}

/// <summary>یک استثنای مجوز برای کاربر.</summary>
public sealed record PermissionOverrideInput
{
    [Required, Range(1, int.MaxValue)]
    public int PermissionId { get; init; }

    /// <summary>1 = اعطا (Allow)، 2 = سلب (Deny)</summary>
    [Required]
    public PermissionEffect Effect { get; init; }

    [Required]
    public ScopeInput Scope { get; init; } = null!;
}

/// <summary>جایگزینی کامل استثناهای مجوز کاربر (چک‌باکس‌های فرم کاربر). کاربر فوراً خارج می‌شود.</summary>
public sealed record UpdatePanelUserPermissionsCommand : BaseQuery<BaseMessageResponse<PanelUserDetailsDto>>
{
    [JsonIgnore] public int Id { get; init; }

    [Required]
    public IReadOnlyList<PermissionOverrideInput> Overrides { get; init; } = [];

    [Required]
    public string RowVersion { get; init; } = null!;
}

public sealed record GetPanelUserEffectivePermissionsQuery(int Id) : BaseQuery<BaseMessageResponse<EffectivePermissionsDto>>;

/// <summary>بازنشانی رمز کاربر توسط ادمین. همهٔ نشست‌های کاربر بسته می‌شود.</summary>
public sealed record ResetPanelUserPasswordCommand : BaseQuery<BaseMessageResponse<bool>>
{
    [JsonIgnore] public int Id { get; init; }

    [Required, StringLength(50, MinimumLength = 8)]
    [RegularExpression(@"^(?=.*[a-z])(?=.*[A-Z])(?=.*\d)(?=.*[^a-zA-Z\d]).+$")]
    public string NewPassword { get; init; } = null!;
}

/// <summary>خروج اجباری کاربر از همهٔ نشست‌ها.</summary>
public sealed record RevokePanelUserSessionsCommand(int Id) : BaseQuery<BaseMessageResponse<bool>>;

// ── خروجی‌ها (بدون رمز و هش) ────────────────────────────────────────────────

public sealed record PanelUserListItemDto(
    int Id, string UserName, string? FullName, string? UserCode, string? BranchCode, string? BranchName, bool IsActive,
    DateTime CreationTime, DateTime? LastLoginAt, IReadOnlyList<RoleAssignmentDto> Roles);

public sealed record PanelUserDetailsDto(
    int Id, string UserName, string? FullName, string? UserCode, string? BranchCode, string? BranchName,
    string? Email, bool IsActive, DateTime CreationTime, DateTime? LastLoginAt, DateTime? LastPermissionChangeAt,
    IReadOnlyList<RoleAssignmentDto> Roles,
    IReadOnlyList<PermissionOverrideDto> Overrides,
    string RowVersion);

public sealed record RoleAssignmentDto(
    int RoleId, string RoleTitle, AccessScopeType ScopeType, string? ScopeId, string? ScopeTitle);

public sealed record PermissionOverrideDto(
    int PermissionId, string Key, string Title, PermissionEffect Effect, AccessScopeType ScopeType, string? ScopeId);

/// <summary>مجوزهای مؤثر: برای هر کلید، دامنه‌های مجاز و ممنوع.</summary>
public sealed record EffectivePermissionsDto(int PermissionVersion, IReadOnlyList<EffectiveGrantDto> Grants);

public sealed record EffectiveGrantDto(
    string Key, PermissionEffect Effect, AccessScopeType ScopeType, string? ScopeId, string Source);
