using FluentValidation;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.Authentication.Request;

namespace OmidBank.BackOffice.Identity.Core.ApplicationService.Validations.Authentication;

public sealed class ResendLoginOtpRequestValidator : AbstractValidator<ResendLoginOtpRequest>
{
    public ResendLoginOtpRequestValidator()
    {
        RuleFor(x => x.OtpTracker).NotEmpty();
    }
}
