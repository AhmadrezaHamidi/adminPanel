using OmidBank.BackOffice.Identity.Core.Contracts.Services.Roles.Request;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.Roles.Response;
using OmidBank.Common.Models.Read.Results;

namespace OmidBank.BackOffice.Identity.Core.Contracts.DAL.Roles;

public interface IRolesQueryRepository
{
    Task<PagedResponse<RoleResponse>> SearchAsync(RoleListRequest request, CancellationToken ct = default);

    Task<IReadOnlyList<string>> MemberUserNamesAsync(Guid roleId, CancellationToken ct = default);

    Task<RoleAccessMatrixResponse> AccessMatrixAsync(CancellationToken ct = default);
}
