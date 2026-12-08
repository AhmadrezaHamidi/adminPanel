using OmidBank.Common.Requests;


namespace OmidBank.AdminPanel.Core.Contracts.Services.PanelUsers.Request;

public record PanelUserListRequest : PagedRequest
{
    public bool? IsActive { get; set; }

    /// <summary>فقط کاربران این Application.</summary>
    public Guid? ApplicationId { get; set; }
}
