using OmidBank.Common.Requests;

namespace OmidBank.IdentityAdmin.Core.Contracts.Services.PanelUsers.Request;

public record ChangePanelUserRolesRequest : BaseRequest
{
    public Guid Id { get; set; }

    public IReadOnlyList<Guid> RoleIds { get; set; } = [];

    public string? CompanyId { get; set; }
}
