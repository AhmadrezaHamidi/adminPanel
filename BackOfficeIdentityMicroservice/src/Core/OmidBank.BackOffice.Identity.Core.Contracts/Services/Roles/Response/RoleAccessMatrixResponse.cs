using OmidBank.BackOffice.Identity.Core.Contracts.Services.Roles.Models;

namespace OmidBank.BackOffice.Identity.Core.Contracts.Services.Roles.Response;

public sealed class RoleAccessMatrixResponse
{
    public IReadOnlyList<MatrixPermissionModel> Permissions { get; set; } = [];

    public IReadOnlyList<MatrixRoleModel> Roles { get; set; } = [];
}
