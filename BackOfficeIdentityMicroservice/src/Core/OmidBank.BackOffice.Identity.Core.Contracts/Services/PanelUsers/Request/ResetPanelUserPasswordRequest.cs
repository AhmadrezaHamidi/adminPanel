using OmidBank.Common.Requests;

namespace OmidBank.BackOffice.Identity.Core.Contracts.Services.PanelUsers.Request;

public record ResetPanelUserPasswordRequest : BaseRequest
{
    public Guid Id { get; set; }

    /// <summary>Ignored: the server generates the temporary password and sends it to the user's mobile.</summary>
    public string? NewPassword { get; set; }
}
