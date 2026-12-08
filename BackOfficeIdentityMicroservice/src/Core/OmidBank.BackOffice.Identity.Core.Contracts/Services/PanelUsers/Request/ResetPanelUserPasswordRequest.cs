using OmidBank.Common.Requests;

namespace OmidBank.BackOffice.Identity.Core.Contracts.Services.PanelUsers.Request;

public record ResetPanelUserPasswordRequest : BaseRequest
{
    public Guid Id { get; set; }

    public string NewPassword { get; set; } = null!;
}
