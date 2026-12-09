using OmidBank.BackOffice.Identity.Core.Contracts.Services.PanelUsers.Models;
using OmidBank.BackOffice.Identity.Core.Domain.PanelUsers;

namespace OmidBank.BackOffice.Identity.Core.Contracts.Services.PanelUsers.Response;

public sealed class PanelUserResponse
{
    public Guid Id { get; set; }

    public string UserName { get; set; } = null!;

    public string? FullName { get; set; }

    public string NationalCode { get; set; } = null!;

    public string MobileNumber { get; set; } = null!;

    public string? Email { get; set; }

    public string? UserCode { get; set; }

    public string? BranchCode { get; set; }

    public string? BranchName { get; set; }

    public string? CompanyId { get; set; }

    public Guid? ApplicationId { get; set; }

    public EPanelUserStatus Status { get; set; }

    public bool MustChangePassword { get; set; }

    /// <summary>When the temporary password stops working; <c>null</c> when there is none or it never expires.</summary>
    public DateTime? TemporaryPasswordExpiresAt { get; set; }

    public DateTime? LastLoginAt { get; set; }

    public IReadOnlyList<PanelUserRoleModel> Roles { get; set; } = [];

    public DateTime CreatedAt { get; set; }

    public DateTime ModifiedAt { get; set; }
}
