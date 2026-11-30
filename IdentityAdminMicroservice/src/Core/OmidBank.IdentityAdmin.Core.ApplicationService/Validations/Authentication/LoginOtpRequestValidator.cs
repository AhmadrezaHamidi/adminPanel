using FluentValidation;
using OmidBank.IdentityAdmin.Core.Contracts.Services.Authentication.Request;

namespace OmidBank.IdentityAdmin.Core.ApplicationService.Validations.Authentication;

public sealed class LoginOtpRequestValidator : AbstractValidator<LoginOtpRequest>
{
    public LoginOtpRequestValidator()
    {
        RuleFor(x => x.OtpTracker).NotEmpty();
        RuleFor(x => x.Code).NotEmpty().MaximumLength(8);
    }
}
