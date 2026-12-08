using OmidBank.Common.Requests;

namespace OmidBank.BackOffice.Identity.Core.Contracts.Services.Authentication.Request;

public record LoginChangePasswordRequest : BaseRequest
{
    public Guid OtpTracker { get; set; }

    public string NewPassword { get; set; } = null!;
}
