using OmidBank.IdentityAdmin.Core.Domain.Roles;

namespace OmidBank.IdentityAdmin.Core.Domain.PanelUsers;

/// <summary>What data the user sees: <see cref="ERoleScope.Global"/> (everything, no id), a branch, or a company.</summary>
public sealed record AccessScope(ERoleScope Type, string? ScopeId)
{
    public static readonly AccessScope Global = new(ERoleScope.Global, null);
}
