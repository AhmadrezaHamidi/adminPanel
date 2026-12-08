using OmidBank.Common.Requests;
using OmidBank.BackOffice.Identity.Core.Domain.Roles;

namespace OmidBank.BackOffice.Identity.Core.Contracts.Services.Roles.Request;

/// <summary>One form for both tabs: «مدیریت مجوزها» (Kind = Role) and «مدیریت گروه‌ها» (Kind = Group).</summary>
public record CreateRoleRequest : BaseRequest
{
    public ERoleKind Kind { get; set; }

    public string PersianTitle { get; set; } = null!;

    public string? Title { get; set; }

    public string? Description { get; set; }

    public ERoleScope Scope { get; set; } = ERoleScope.Global;

    public bool IsActive { get; set; } = true;

    public IReadOnlyList<Guid> PermissionIds { get; set; } = [];

    /// <summary>Users added in the form, by user name.</summary>
    public IReadOnlyList<string> UserNames { get; set; } = [];

    /// <summary>پایان عضویت (دسترسی موقت)؛ خالی = بدون پایان. بعد از این زمان نقش دسترسی نمی‌دهد.</summary>
    public DateTime? MembersValidUntil { get; set; }
}
