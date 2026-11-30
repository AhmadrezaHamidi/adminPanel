using OmidBank.IdentityAdmin.Core.Contracts.Services.Common.Models;
using OmidBank.IdentityAdmin.Core.Contracts.Services.Permissions.Request;
using OmidBank.IdentityAdmin.Core.Contracts.Services.Permissions.Response;

namespace OmidBank.IdentityAdmin.Core.Contracts.DAL.Permissions;

public interface IPermissionsQueryRepository
{
    Task<PagedResponse<PermissionResponse>> SearchAsync(PermissionListRequest request, CancellationToken ct = default);

    /// <summary>Keys of the active permissions granted by these roles, with the role that grants each one.</summary>
    Task<IReadOnlyList<RolePermissionKey>> ActiveKeysAsync(IReadOnlyCollection<Guid> roleIds, CancellationToken ct = default);
}
