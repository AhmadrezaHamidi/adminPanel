using OmidBank.Common.Requests;

namespace OmidBank.AdminPanel.Core.Contracts.Services.Authentication.Request;

public record ResendLoginOtpRequest : BaseRequest
{
    public Guid OtpTracker { get; set; }
}
