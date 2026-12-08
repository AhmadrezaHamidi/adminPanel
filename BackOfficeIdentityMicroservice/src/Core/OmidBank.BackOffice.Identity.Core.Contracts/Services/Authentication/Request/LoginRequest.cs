using OmidBank.Common.Requests;

namespace OmidBank.BackOffice.Identity.Core.Contracts.Services.Authentication.Request;

public record LoginRequest : BaseRequest
{
    public string UserName { get; set; } = null!;

    public string Password { get; set; } = null!;

    public Guid CaptchaToken { get; set; }

    public string CaptchaValue { get; set; } = null!;
}
