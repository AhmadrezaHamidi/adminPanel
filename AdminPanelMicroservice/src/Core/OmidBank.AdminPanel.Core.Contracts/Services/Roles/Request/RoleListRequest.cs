using OmidBank.AdminPanel.Core.Contracts.Services.Common.Request;
using OmidBank.AdminPanel.Core.Domain.Roles;

namespace OmidBank.AdminPanel.Core.Contracts.Services.Roles.Request;

public record RoleListRequest : PagedRequest
{
    public ERoleKind Kind { get; set; } = ERoleKind.Role;
}
