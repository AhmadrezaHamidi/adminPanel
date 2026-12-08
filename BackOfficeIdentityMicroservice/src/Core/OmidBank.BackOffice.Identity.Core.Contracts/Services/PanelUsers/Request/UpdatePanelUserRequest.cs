using OmidBank.Common.Requests;

namespace OmidBank.BackOffice.Identity.Core.Contracts.Services.PanelUsers.Request;

public record UpdatePanelUserRequest : BaseRequest
{
    public Guid Id { get; set; }

    /// <summary>Optional rename (pentest WSTG-AUTH-08: rename the seeded <c>admin</c>).</summary>
    public string? UserName { get; set; }

    public string? FullName { get; set; }

    public string NationalCode { get; set; } = null!;

    public string MobileNumber { get; set; } = null!;

    public string? Email { get; set; }

    public string? UserCode { get; set; }

    public string? BranchCode { get; set; }

    public string? BranchName { get; set; }

    /// <summary>Application (BusinessId) این کاربر؛ خالی = بدون تغییر.</summary>
    public Guid? ApplicationId { get; set; }
}
