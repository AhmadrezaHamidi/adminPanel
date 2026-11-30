namespace OmidBank.IdentityAdmin.Core.Domain.PanelUsers;

/// <summary>The editable, non-identity fields of the «تعریف کاربر» form.</summary>
public sealed record PanelUserDetails(
    string? FullName,
    string? Email,
    string? UserCode,
    string? BranchCode,
    string? BranchName);
