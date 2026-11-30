using OmidBank.IdentityAdmin.Core.Domain.Roles;

namespace OmidBank.IdentityAdmin.Core.Contracts.Services.Roles.Models;

public sealed class MatrixRoleModel
{
    public Guid Id { get; set; }

    public ERoleKind Kind { get; set; }

    public string PersianTitle { get; set; } = null!;

    public IReadOnlyList<Guid> PermissionIds { get; set; } = [];
}
