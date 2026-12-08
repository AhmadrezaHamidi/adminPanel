using OmidBank.Common.Requests;

namespace OmidBank.BackOffice.Identity.Core.Contracts.Services.PanelUsers.Request;

public record ChangePanelUserRolesRequest : BaseRequest
{
    public Guid Id { get; set; }

    public IReadOnlyList<Guid> RoleIds { get; set; } = [];

    public string? CompanyId { get; set; }

    /// <summary>پایان عضویت (دسترسی موقت)؛ خالی = بدون پایان. بعد از این زمان نقش دسترسی نمی‌دهد.</summary>
    public DateTime? ValidUntil { get; set; }
}
