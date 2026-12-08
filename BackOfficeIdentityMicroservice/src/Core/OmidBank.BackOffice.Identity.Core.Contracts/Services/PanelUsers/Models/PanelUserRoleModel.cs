using OmidBank.BackOffice.Identity.Core.Domain.Roles;

namespace OmidBank.BackOffice.Identity.Core.Contracts.Services.PanelUsers.Models;

public sealed class PanelUserRoleModel
{
    public Guid RoleId { get; set; }

    public string PersianTitle { get; set; } = null!;

    public ERoleKind Kind { get; set; }

    public ERoleScope Scope { get; set; }

    /// <summary>پایان عضویت؛ <c>null</c> = بدون پایان.</summary>
    public DateTime? ValidUntil { get; set; }
}
