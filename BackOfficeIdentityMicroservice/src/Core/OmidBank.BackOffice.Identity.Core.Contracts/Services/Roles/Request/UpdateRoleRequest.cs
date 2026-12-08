using OmidBank.Common.Requests;

namespace OmidBank.BackOffice.Identity.Core.Contracts.Services.Roles.Request;

/// <summary>The kind and the scope of a role do not change; the member list is replaced with <see cref="UserNames"/>.</summary>
public record UpdateRoleRequest : BaseRequest
{
    public Guid Id { get; set; }

    public string PersianTitle { get; set; } = null!;

    public string? Title { get; set; }

    public string? Description { get; set; }

    public bool IsActive { get; set; } = true;

    public IReadOnlyList<Guid> PermissionIds { get; set; } = [];

    public IReadOnlyList<string> UserNames { get; set; } = [];

    /// <summary>پایان عضویت (دسترسی موقت)؛ خالی = بدون پایان. بعد از این زمان نقش دسترسی نمی‌دهد.</summary>
    public DateTime? MembersValidUntil { get; set; }
}
