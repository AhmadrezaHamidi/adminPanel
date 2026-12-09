using OmidBank.Common.Requests;

namespace OmidBank.BackOffice.Identity.Core.Contracts.Services.Authentication.Request;

public record StepUpRequest : BaseRequest
{
    public string Password { get; set; } = null!;
}
