namespace OmidBank.IdentityAdmin.Core.Domain.Roles;

/// <summary>Data scope of a role: everything, the user's branch, or the user's company (Facility).</summary>
public enum ERoleScope
{
    Global = 0,
    Branch = 1,
    Company = 2
}
