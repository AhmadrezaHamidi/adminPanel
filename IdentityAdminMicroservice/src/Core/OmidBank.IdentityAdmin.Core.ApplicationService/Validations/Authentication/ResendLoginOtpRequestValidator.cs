using FluentValidation;
using OmidBank.IdentityAdmin.Core.Contracts.Services.Authentication.Request;

namespace OmidBank.IdentityAdmin.Core.ApplicationService.Validations.Authentication;

public sealed class ResendLoginOtpRequestValidator : AbstractValidator<ResendLoginOtpRequest>
{
    public ResendLoginOtpRequestValidator()
    {
        RuleFor(x => x.OtpTracker).NotEmpty();
    }
}
