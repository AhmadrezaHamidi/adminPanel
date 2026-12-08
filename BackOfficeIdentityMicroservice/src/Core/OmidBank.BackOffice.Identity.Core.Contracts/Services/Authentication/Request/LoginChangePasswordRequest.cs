using OmidBank.Common.Requests;

namespace OmidBank.AdminPanel.Core.Contracts.Services.Authentication.Request;

public record LoginChangePasswordRequest : BaseRequest
{
    public Guid OtpTracker { get; set; }

    public string NewPassword { get; set; } = null!;
}
