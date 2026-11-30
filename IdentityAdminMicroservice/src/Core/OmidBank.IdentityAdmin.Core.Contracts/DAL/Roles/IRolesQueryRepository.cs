using OmidBank.IdentityAdmin.Core.Contracts.Services.Common.Models;
using OmidBank.IdentityAdmin.Core.Contracts.Services.Roles.Request;
using OmidBank.IdentityAdmin.Core.Contracts.Services.Roles.Response;

namespace OmidBank.IdentityAdmin.Core.Contracts.DAL.Roles;

public interface IRolesQueryRepository
{
    Task<PagedResponse<RoleResponse>> SearchAsync(RoleListRequest request, CancellationToken ct = default);

    Task<IReadOnlyList<string>> MemberUserNamesAsync(Guid roleId, CancellationToken ct = default);

    Task<RoleAccessMatrixResponse> AccessMatrixAsync(CancellationToken ct = default);
}
