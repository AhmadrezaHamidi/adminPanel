using OmidBank.IdentityAdmin.Core.Contracts.Services.Common.Request;
using OmidBank.IdentityAdmin.Core.Domain.Roles;

namespace OmidBank.IdentityAdmin.Core.Contracts.Services.Roles.Request;

public record RoleListRequest : PagedRequest
{
    public ERoleKind Kind { get; set; } = ERoleKind.Role;
}
