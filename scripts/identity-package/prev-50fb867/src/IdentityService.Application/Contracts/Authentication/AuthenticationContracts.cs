using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using IdentityService.Application.Contracts.UserManagement;
using IdentityService.Domain.Authorization;
using OmidBank.Common.Base.Shared;
using OmidBank.Common.Interface;

namespace IdentityService.Application.Contracts.Authentication;

// LoginQuery (با اعتبارسنجی) در Handler/Admin/LoginHandler.cs است؛ GenerateCaptcha، MainMenu و Logout همان کد فعلی‌اند.

/// <summary>اطلاعات کاربر جاری و مجوزهایش (برای مخفی کردن دکمه‌ها در فرانت).</summary>
public sealed record GetMeQuery : BaseQuery<BaseMessageResponse<MeDto>>;

public sealed record MeDto(
    int Id,
    string UserName,
    string? FullName,
    string? UserCode,
    string? BranchCode,
    string? BranchName,
    IReadOnlyList<MeRoleDto> Roles,
    IReadOnlyList<MePermissionDto> Permissions,
    int PermissionVersion);

public sealed record MeRoleDto(int RoleId, string PersianTitle, AccessScopeType ScopeType, string? ScopeId);

/// <summary>یک مجوز با دامنه‌هایش؛ فرانت با Key دکمه‌ها را نمایش/مخفی می‌کند.</summary>
public sealed record MePermissionDto(string Key, IReadOnlyList<MeScopeDto> Scopes);

public sealed record MeScopeDto(AccessScopeType ScopeType, string? ScopeId);

/// <summary>تغییر رمز توسط خود کاربر. بقیهٔ نشست‌هایش بسته می‌شود.</summary>
public sealed record ChangeOwnPasswordCommand : BaseQuery<BaseMessageResponse<bool>>
{
    [Required, StringLength(50, MinimumLength = 1)]
    public string CurrentPassword { get; init; } = null!;

    [Required, StringLength(50, MinimumLength = 8)]
    [RegularExpression(@"^(?=.*[a-z])(?=.*[A-Z])(?=.*\d)(?=.*[^a-zA-Z\d]).+$",
        ErrorMessage = "رمز باید حرف بزرگ، حرف کوچک، عدد و نماد داشته باشد")]
    public string NewPassword { get; init; } = null!;

    [Required, Compare(nameof(NewPassword), ErrorMessage = "تکرار رمز با رمز جدید یکی نیست")]
    public string ConfirmNewPassword { get; init; } = null!;

    /// <summary>توکن نشست فعلی؛ این نشست باز می‌ماند و بقیه بسته می‌شوند. کنترلر پر می‌کند.</summary>
    [JsonIgnore]
    public string? CurrentToken { get; init; }
}
