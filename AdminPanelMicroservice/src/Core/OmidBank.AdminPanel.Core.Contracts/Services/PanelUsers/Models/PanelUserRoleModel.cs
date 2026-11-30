using OmidBank.AdminPanel.Core.Domain.Roles;

namespace OmidBank.AdminPanel.Core.Contracts.Services.PanelUsers.Models;

public sealed class PanelUserRoleModel
{
    public Guid RoleId { get; set; }

    public string PersianTitle { get; set; } = null!;

    public ERoleKind Kind { get; set; }

    public ERoleScope Scope { get; set; }
}
