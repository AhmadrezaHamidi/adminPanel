using OmidBank.BackOffice.Identity.Core.Domain.Roles;
using OmidBank.Common.Requests;

namespace OmidBank.BackOffice.Identity.Core.Contracts.Services.Roles.Request;

public record RoleListRequest : PagedRequest
{
    public ERoleKind Kind { get; set; } = ERoleKind.Role;
}
