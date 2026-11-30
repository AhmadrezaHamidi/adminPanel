using OmidBank.Common.Requests;

namespace OmidBank.IdentityAdmin.Core.Contracts.Services.PanelUsers.Request;

public record ResetPanelUserPasswordRequest : BaseRequest
{
    public Guid Id { get; set; }

    public string NewPassword { get; set; } = null!;
}
