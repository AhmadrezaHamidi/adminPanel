using OmidBank.IdentityAdmin.Core.Domain.Roles;

namespace OmidBank.IdentityAdmin.Core.Contracts.Services.PanelUsers.Models;

public sealed class PanelUserRoleModel
{
    public Guid RoleId { get; set; }

    public string PersianTitle { get; set; } = null!;

    public ERoleKind Kind { get; set; }

    public ERoleScope Scope { get; set; }
}
