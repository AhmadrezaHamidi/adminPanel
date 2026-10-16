using System.ComponentModel.DataAnnotations;
using IdentityService.Domain.Authorization;
using OmidBank.Common.Base.Shared;
using OmidBank.Common.Interface;

namespace IdentityService.Application.Contracts.UserManagement;

// ── لاگ امنیتی (گزارش تغییرات، فیلتر «کاربر») ─────────────────────────────

public sealed record SearchSecurityAuditQuery : PagedQuery<BaseMessageResponse<PagedResponse<SecurityAuditItemDto>>>
{
    /// <summary>نوع عملیات، مثل User.Created یا Role.PermissionsChanged</summary>
    [StringLength(60)]
    public string? Action { get; init; }

    /// <summary>نوع هدف: PanelUser، Role، Permission، Session</summary>
    [StringLength(60)]
    public string? TargetType { get; init; }

    [StringLength(50)]
    public string? TargetId { get; init; }

    public int? ActorPanelUserId { get; init; }

    public DateTime? From { get; init; }

    public DateTime? To { get; init; }
}

public sealed record SecurityAuditItemDto(
    long Id, string Action, int? ActorPanelUserId, string? ActorName,
    string TargetType, string? TargetId, string? BeforeJson, string? AfterJson,
    string? Ip, DateTime CreatedAt);

// ── Lookupها برای فرم کاربر ────────────────────────────────────────────────

/// <summary>نقش‌ها/گروه‌های فعال برای Dropdown (بدون صفحه‌بندی).</summary>
public sealed record GetRoleLookupQuery : BaseQuery<BaseMessageResponse<IReadOnlyList<RoleLookupDto>>>
{
    public PanelRoleKind? Kind { get; init; }
}

public sealed record RoleLookupDto(int Id, string PersianTitle, PanelRoleKind Kind, AccessScopeType AllowedScopeType);

/// <summary>جستجوی شعب. ⚠ منبع داده هنوز مشخص نیست (تصمیم D6).</summary>
public sealed record GetBranchLookupQuery : BaseQuery<BaseMessageResponse<IReadOnlyList<LookupItemDto>>>
{
    [StringLength(50)]
    public string? Term { get; init; }
}

/// <summary>جستجوی شرکت‌ها از سرویس Facility.</summary>
public sealed record GetCompanyLookupQuery : BaseQuery<BaseMessageResponse<IReadOnlyList<LookupItemDto>>>
{
    [StringLength(50)]
    public string? Term { get; init; }
}
