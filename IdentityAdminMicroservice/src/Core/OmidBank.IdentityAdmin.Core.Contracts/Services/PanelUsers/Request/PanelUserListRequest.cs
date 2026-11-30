using OmidBank.IdentityAdmin.Core.Contracts.Services.Common.Request;

namespace OmidBank.IdentityAdmin.Core.Contracts.Services.PanelUsers.Request;

public record PanelUserListRequest : PagedRequest
{
    public bool? IsActive { get; set; }
}
