using OmidBank.AdminPanel.Core.Contracts.Services.Common.Models;
using OmidBank.AdminPanel.Core.Contracts.Services.Roles.Request;
using OmidBank.AdminPanel.Core.Contracts.Services.Roles.Response;

namespace OmidBank.AdminPanel.Core.Contracts.DAL.Roles;

public interface IRolesQueryRepository
{
    Task<PagedResponse<RoleResponse>> SearchAsync(RoleListRequest request, CancellationToken ct = default);

    Task<IReadOnlyList<string>> MemberUserNamesAsync(Guid roleId, CancellationToken ct = default);

    Task<RoleAccessMatrixResponse> AccessMatrixAsync(CancellationToken ct = default);
}
