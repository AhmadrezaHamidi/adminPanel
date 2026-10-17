using System.ComponentModel.DataAnnotations;
using IdentityService.Domain.Authorization;
using IdentityService.Domain.Entity;
using OmidBank.Common.Base.Shared;
using OmidBank.Common.Interface;

namespace IdentityService.Application.Contracts.Authentication;

/// <summary>
/// سرویس‌به‌سرویس (Facility ← Identity): توکن کاربر پنل را به کاربر + مجوزهای لحظه‌ای تبدیل می‌کند.
/// Facility با این پاسخ هر Endpoint را با کلید و دامنهٔ منبع چک می‌کند و «ثبت‌کننده» را می‌سازد.
/// </summary>
public sealed record ResolvePanelSessionQuery : BaseQuery<BaseMessageResponse<PanelSessionDto>>
{
    /// <summary>همان توکن کوکی کاربر که به Facility رسیده.</summary>
    [Required, StringLength(4000)]
    public string Token { get; init; } = null!;
}

/// <param name="PermissionVersion">Facility می‌تواند پاسخ را با کلید (توکن، نسخه) چند ثانیه کش کند.</param>
/// <param name="Grants">مجوزهای Allow و Deny با دامنه؛ با EffectivePermissions.FromSnapshot دوباره ساخته می‌شود.</param>
public sealed record PanelSessionDto(
    int PanelUserId,
    string UserName,
    string? FullName,
    string? UserCode,
    string? BranchCode,
    string? BranchName,
    int PermissionVersion,
    IReadOnlyList<PanelSessionGrantDto> Grants);

public sealed record PanelSessionGrantDto(string Key, PermissionEffect Effect, AccessScopeType ScopeType, string? ScopeId);
