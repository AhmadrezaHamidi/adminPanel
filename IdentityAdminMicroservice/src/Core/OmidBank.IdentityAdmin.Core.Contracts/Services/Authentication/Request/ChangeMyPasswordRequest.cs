using OmidBank.Common.Requests;

namespace OmidBank.IdentityAdmin.Core.Contracts.Services.Authentication.Request;

public record ChangeMyPasswordRequest : BaseRequest
{
    public string CurrentPassword { get; set; } = null!;

    public string NewPassword { get; set; } = null!;
}
