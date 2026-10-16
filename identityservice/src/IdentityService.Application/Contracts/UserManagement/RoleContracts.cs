using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using IdentityService.Domain.Authorization;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using OmidBank.Common.Base.Shared;
using OmidBank.Common.Interface;

namespace IdentityService.Application.Contracts.UserManagement;

// ── تب ۲ و ۳: نقش‌ها (Kind = 0) و گروه‌ها (Kind = 1) ──────────────────────
// هر دو یک قرارداد دارند؛ Kind را کنترلر از روی مسیر تعیین می‌کند (JsonIgnore).

public enum PanelRoleKind
{
    Role = 0,
    Group = 1,
}

public sealed record SearchRolesQuery : PagedQuery<BaseMessageResponse<PagedResponse<RoleListItemDto>>>
{
    /// <summary>از مسیر (Roles/Groups)؛ از QueryString هم Bind نمی‌شود.</summary>
    [JsonIgnore, BindNever]
    public PanelRoleKind Kind { get; init; }

    public bool? IsActive { get; init; }
}

public sealed record GetRoleQuery : BaseQuery<BaseMessageResponse<RoleDetailsDto>>
{
    [JsonIgnore] public int Id { get; init; }
    [JsonIgnore] public PanelRoleKind Kind { get; init; }
}

/// <summary>ایجاد نقش/گروه.</summary>
public sealed record CreateRoleCommand : BaseQuery<BaseMessageResponse<RoleDetailsDto>>
{
    [JsonIgnore]
    public PanelRoleKind Kind { get; init; }

    /// <summary>نام لاتین/کلیدی نقش (یکتا به‌ازای نوع)</summary>
    [Required, StringLength(100, MinimumLength = 2)]
    [RegularExpression(@"^[a-zA-Z0-9_.-]+$", ErrorMessage = "فقط حروف و اعداد لاتین، _ . -")]
    public string Title { get; init; } = null!;

    /// <summary>نام فارسی نمایشی</summary>
    [Required, StringLength(100, MinimumLength = 2)]
    public string PersianTitle { get; init; } = null!;

    [StringLength(500)]
    public string? Description { get; init; }

    /// <summary>دامنه‌ای که این نقش با آن به کاربر داده می‌شود: 0 سراسری، 1 شعبه، 2 شرکت</summary>
    [Required]
    public AccessScopeType AllowedScopeType { get; init; }

    /// <summary>مجوزهای اولیه (اختیاری)</summary>
    public IReadOnlyList<int> PermissionIds { get; init; } = [];
}

/// <summary>ویرایش اطلاعات نقش/گروه (مجوزها جدا با UpdateRolePermissions).</summary>
public sealed record UpdateRoleCommand : BaseQuery<BaseMessageResponse<RoleDetailsDto>>
{
    [JsonIgnore] public int Id { get; init; }
    [JsonIgnore] public PanelRoleKind Kind { get; init; }

    [Required, StringLength(100, MinimumLength = 2)]
    [RegularExpression(@"^[a-zA-Z0-9_.-]+$")]
    public string Title { get; init; } = null!;

    [Required, StringLength(100, MinimumLength = 2)]
    public string PersianTitle { get; init; } = null!;

    [StringLength(500)]
    public string? Description { get; init; }

    /// <summary>برای نقش سیستمی یا نقشی که انتساب دارد قابل تغییر نیست.</summary>
    [Required]
    public AccessScopeType AllowedScopeType { get; init; }

    /// <summary>از GetRole دریافت و بدون تغییر برگردانده شود (کنترل هم‌زمانی).</summary>
    [Required]
    public string RowVersion { get; init; } = null!;
}

/// <summary>فعال/غیرفعال کردن نقش/گروه. نقش سیستمی قابل غیرفعال‌سازی نیست.</summary>
public sealed record SetRoleActiveCommand : BaseQuery<BaseMessageResponse<bool>>
{
    [JsonIgnore] public int Id { get; init; }
    [JsonIgnore] public PanelRoleKind Kind { get; init; }

    public bool IsActive { get; init; }
}

/// <summary>جایگزینی کامل مجوزهای نقش/گروه (چک‌باکس‌ها). نشست همهٔ کاربران این نقش باطل می‌شود.</summary>
public sealed record UpdateRolePermissionsCommand : BaseQuery<BaseMessageResponse<RoleDetailsDto>>
{
    [JsonIgnore] public int Id { get; init; }
    [JsonIgnore] public PanelRoleKind Kind { get; init; }

    [Required]
    public IReadOnlyList<int> PermissionIds { get; init; } = [];

    [Required]
    public string RowVersion { get; init; } = null!;
}

/// <summary>ماتریس نقش × مجوز (فقط خواندنی).</summary>
public sealed record GetAccessMatrixQuery : BaseQuery<BaseMessageResponse<AccessMatrixDto>>
{
    /// <summary>0 نقش، 1 گروه، خالی = هر دو</summary>
    public PanelRoleKind? Kind { get; init; }

    [StringLength(30)]
    public string? ServiceName { get; init; }
}

public sealed record RoleListItemDto(
    int Id, string Title, string PersianTitle, PanelRoleKind Kind, AccessScopeType AllowedScopeType,
    bool IsSystem, bool IsActive, int UserCount, DateTime? CreatedAt);

public sealed record RoleDetailsDto(
    int Id, string Title, string PersianTitle, string? Description, PanelRoleKind Kind,
    AccessScopeType AllowedScopeType, bool IsSystem, bool IsActive,
    IReadOnlyList<int> PermissionIds, int UserCount,
    DateTime? CreatedAt, string? CreatedBy, DateTime? UpdatedAt, string? UpdatedBy,
    string RowVersion);

public sealed record AccessMatrixDto(
    IReadOnlyList<AccessMatrixRoleDto> Roles,
    IReadOnlyList<PermissionListItemDto> Permissions);

/// <param name="RowVersion">برای ذخیرهٔ گروهی ماتریس (PUT AccessMatrix) همین مقدار برگردانده شود.</param>
public sealed record AccessMatrixRoleDto(int RoleId, string PersianTitle, PanelRoleKind Kind, bool IsSystem,
    IReadOnlyList<int> PermissionIds, string RowVersion);

/// <summary>
/// ذخیرهٔ گروهی ماتریس نقش × مجوز (دکمهٔ «ذخیرهٔ دسترسی نقش‌ها»). فقط نقش‌هایی که تغییر کرده‌اند را بفرست.
/// همه یا هیچ: اگر یک نقش خطا داشته باشد، هیچ نقشی تغییر نمی‌کند.
/// </summary>
public sealed record UpdateAccessMatrixCommand : BaseQuery<BaseMessageResponse<AccessMatrixDto>>
{
    /// <summary>از مسیر تعیین می‌شود (نقش).</summary>
    [JsonIgnore] public PanelRoleKind Kind { get; init; }

    [Required, MinLength(1), MaxLength(100)]
    public IReadOnlyList<AccessMatrixRoleInput> Roles { get; init; } = [];
}

public sealed record AccessMatrixRoleInput
{
    [Required, Range(1, int.MaxValue)]
    public int RoleId { get; init; }

    /// <summary>فهرست کامل مجوزهای نقش بعد از ذخیره (نه فقط تغییرات).</summary>
    [Required]
    public IReadOnlyList<int> PermissionIds { get; init; } = [];

    /// <summary>همان RowVersion دریافتی از GET AccessMatrix.</summary>
    [Required]
    public string RowVersion { get; init; } = null!;
}
