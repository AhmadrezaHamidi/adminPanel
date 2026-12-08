using OmidBank.BackOffice.Identity.Core.Contracts.Services.Permissions.Request;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.Permissions.Response;
using OmidBank.Common.Models.Read.Results;

namespace OmidBank.BackOffice.Identity.Core.Contracts.DAL.Permissions;

public interface IPermissionsQueryRepository
{
    Task<PagedResponse<PermissionResponse>> SearchAsync(PermissionListRequest request, CancellationToken ct = default);

    /// <summary>Keys of the active permissions granted by these roles, with the role that grants each one.</summary>
    Task<IReadOnlyList<RolePermissionKey>> ActiveKeysAsync(IReadOnlyCollection<Guid> roleIds, CancellationToken ct = default);
}
