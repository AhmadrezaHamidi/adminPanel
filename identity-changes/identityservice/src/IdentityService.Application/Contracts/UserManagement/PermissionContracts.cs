using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using IdentityService.Domain.Entity;
using OmidBank.Common.Base.Shared;
using OmidBank.Common.Interface;

namespace IdentityService.Application.Contracts.UserManagement;

// ── تب ۱: مدیریت دسترسی‌ها (کاتالوگ مجوز) ─────────────────────────────────
// کاتالوگ = ردیف‌های PanelMenu که PermissionKey دارند (Id همان PanelMenu.Id است).
// ردیف‌ها با Seed ساخته می‌شوند (کد باید کلیدشان را بشناسد)؛ از UI فقط
// عنوان، توضیح و فعال‌بودن قابل ویرایش است.

/// <summary>جستجوی مجوزها.</summary>
public sealed record SearchPermissionsQuery : PagedQuery<BaseMessageResponse<PagedResponse<PermissionListItemDto>>>
{
    /// <summary>فیلتر سرویس: Admin یا Facility</summary>
    [StringLength(30)]
    public string? ServiceName { get; init; }

    /// <summary>فقط فعال/غیرفعال</summary>
    public bool? IsActive { get; init; }
}

/// <summary>درخت کامل مجوزها برای فرم چک‌باکسی (بدون صفحه‌بندی).</summary>
public sealed record GetPermissionTreeQuery : BaseQuery<BaseMessageResponse<IReadOnlyList<PermissionTreeNodeDto>>>
{
    /// <summary>فیلتر سرویس: Admin یا Facility (خالی = همه)</summary>
    [StringLength(30)]
    public string? ServiceName { get; init; }
}

public sealed record GetPermissionQuery(int Id) : BaseQuery<BaseMessageResponse<PermissionDetailsDto>>;

/// <summary>ویرایش نمایشی مجوز. کلید (Key) قابل تغییر نیست.</summary>
public sealed record UpdatePermissionCommand : BaseQuery<BaseMessageResponse<PermissionDetailsDto>>
{
    [JsonIgnore]
    public int Id { get; init; }

    [Required, StringLength(150, MinimumLength = 2)]
    public string Title { get; init; } = null!;

    [StringLength(500)]
    public string? Description { get; init; }

    /// <summary>غیرفعال‌سازی، دسترسی همهٔ دارندگان را قطع می‌کند (حداکثر بعد از کش ۳۰ ثانیه‌ای مجوز).</summary>
    public bool IsActive { get; init; }
}

public sealed record PermissionListItemDto(
    int Id, string Key, string ServiceName, PermissionKind Kind, string Title, int? ParentId, bool IsActive);

public sealed record PermissionTreeNodeDto(
    int Id, string Key, PermissionKind Kind, string Title, string? Description, bool IsActive,
    IReadOnlyList<PermissionTreeNodeDto> Children);

public sealed record PermissionDetailsDto(
    int Id, string Key, string ServiceName, PermissionKind Kind, string Title, string? Description,
    int? ParentId, bool IsActive, DateTime CreatedAt);
