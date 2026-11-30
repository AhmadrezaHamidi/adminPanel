using OmidBank.IdentityAdmin.Core.Contracts.Services.Common.Models;
using OmidBank.IdentityAdmin.Core.Contracts.Services.PanelUsers.Request;
using OmidBank.IdentityAdmin.Core.Contracts.Services.PanelUsers.Response;

namespace OmidBank.IdentityAdmin.Core.Contracts.DAL.PanelUsers;

public interface IPanelUsersQueryRepository
{
    Task<PagedResponse<PanelUserResponse>> SearchAsync(PanelUserListRequest request, CancellationToken ct = default);
}
