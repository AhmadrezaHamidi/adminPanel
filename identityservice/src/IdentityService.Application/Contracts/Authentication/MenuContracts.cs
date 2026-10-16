using OmidBank.Common.Base.Shared;
using OmidBank.Common.Interface;

namespace IdentityService.Application.Contracts.Authentication;

/// <summary>
/// R2 — منوی کاربر جاری. جایگزین MainMenuQuery(Token) فعلی:
/// منو از مجوزهای مؤثر لحظه‌ای ساخته می‌شود، نه از Claim «menus» داخل JWT.
/// </summary>
public sealed record GetPanelMenuQuery : BaseQuery<BaseMessageResponse<IReadOnlyList<PanelMenuItemDto>>>;

/// <param name="RequiredPermission">کلید مجوز دیدن این تب؛ فرانت می‌تواند برای Route Guard استفاده کند.</param>
public sealed record PanelMenuItemDto(
    int Id,
    string Title,
    string? EnTitle,
    string? Url,
    string? IconName,
    string? RequiredPermission,
    IReadOnlyList<PanelMenuItemDto> Children);

/// <summary>ردیف خام منو از دیتابیس (فقط منوهای فعال).</summary>
public sealed record PanelMenuRow(
    int Id,
    int? ParentId,
    string Title,
    string? EnTitle,
    string? Url,
    string? IconName,
    int SortOrder,
    string? RequiredPermissionKey,
    bool RequiredPermissionIsActive);
