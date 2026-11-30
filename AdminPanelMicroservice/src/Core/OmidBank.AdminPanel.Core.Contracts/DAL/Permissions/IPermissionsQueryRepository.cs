using OmidBank.AdminPanel.Core.Contracts.Services.Common.Models;
using OmidBank.AdminPanel.Core.Contracts.Services.Permissions.Request;
using OmidBank.AdminPanel.Core.Contracts.Services.Permissions.Response;

namespace OmidBank.AdminPanel.Core.Contracts.DAL.Permissions;

public interface IPermissionsQueryRepository
{
    Task<PagedResponse<PermissionResponse>> SearchAsync(PermissionListRequest request, CancellationToken ct = default);

    /// <summary>Keys of the active permissions granted by these roles, with the role that grants each one.</summary>
    Task<IReadOnlyList<RolePermissionKey>> ActiveKeysAsync(IReadOnlyCollection<Guid> roleIds, CancellationToken ct = default);
}
