using OmidBank.Common.Requests;

namespace OmidBank.BackOffice.Identity.Core.Contracts.Services.PanelUsers.Request;

/// <summary>«تعریف کاربر».</summary>
public record CreatePanelUserRequest : BaseRequest
{
    public string UserName { get; set; } = null!;

    public string? FullName { get; set; }

    public string NationalCode { get; set; } = null!;

    public string MobileNumber { get; set; } = null!;

    public string? Email { get; set; }

    public string? UserCode { get; set; }

    public string? BranchCode { get; set; }

    public string? BranchName { get; set; }

    /// <summary>Facility company id, for a company role.</summary>
    public string? CompanyId { get; set; }

    public IReadOnlyList<Guid> RoleIds { get; set; } = [];

    /// <summary>Application (BusinessId) این کاربر؛ خالی = بدون Application.</summary>
    public Guid? ApplicationId { get; set; }

    /// <summary>Temporary password; the user must change it at the first login.</summary>
    public string Password { get; set; } = null!;
}
