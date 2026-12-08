using OmidBank.AdminPanel.Core.Contracts.Services.PanelUsers.Request;
using OmidBank.AdminPanel.Core.Contracts.Services.PanelUsers.Response;
using OmidBank.Common.Models.Read.Results;

namespace OmidBank.AdminPanel.Core.Contracts.DAL.PanelUsers;

public interface IPanelUsersQueryRepository
{
    Task<PagedResponse<PanelUserResponse>> SearchAsync(PanelUserListRequest request, CancellationToken ct = default);
}
