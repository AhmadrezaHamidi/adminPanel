using OmidBank.Common.Requests;

namespace OmidBank.AdminPanel.Core.Contracts.Services.Authentication.Request;

public record LoginOtpRequest : BaseRequest
{
    public Guid OtpTracker { get; set; }

    public string Code { get; set; } = null!;
}
