using OmidBank.Common.Models.Read.Results;
using OmidBank.IdentityAdmin.Core.Contracts.Services.Common.Models;
using OmidBank.IdentityAdmin.Core.Contracts.Services.Roles.Request;
using OmidBank.IdentityAdmin.Core.Contracts.Services.Roles.Response;

namespace OmidBank.IdentityAdmin.Core.Contracts.Services.Roles.Abstractions;

public interface IRoleService
{
    Task<Result<RoleDetailResponse>> Create(CreateRoleRequest request, CancellationToken ct);

    Task<Result<RoleDetailResponse>> Update(UpdateRoleRequest request, CancellationToken ct);

    Task<Result<RoleDetailResponse>> SetActive(Guid id, bool isActive, CancellationToken ct);

    Task<Result<RoleDetailResponse>> Get(Guid id, CancellationToken ct);

    Task<Result<PagedResponse<RoleResponse>>> List(RoleListRequest request, CancellationToken ct);

    /// <summary>Which role/group grants which permission.</summary>
    Task<Result<RoleAccessMatrixResponse>> AccessMatrix(CancellationToken ct);
}
