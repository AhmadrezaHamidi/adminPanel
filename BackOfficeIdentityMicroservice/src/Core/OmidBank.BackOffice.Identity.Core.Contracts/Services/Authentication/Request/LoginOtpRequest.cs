using OmidBank.Common.Requests;

namespace OmidBank.BackOffice.Identity.Core.Contracts.Services.Authentication.Request;

public record LoginOtpRequest : BaseRequest
{
    public Guid OtpTracker { get; set; }

    public string Code { get; set; } = null!;
}
