using OmidBank.AdminPanel.Core.Domain.Roles;
using OmidBank.Common.Requests;

namespace OmidBank.AdminPanel.Core.Contracts.Services.Roles.Request;

public record RoleListRequest : PagedRequest
{
    public ERoleKind Kind { get; set; } = ERoleKind.Role;
}
