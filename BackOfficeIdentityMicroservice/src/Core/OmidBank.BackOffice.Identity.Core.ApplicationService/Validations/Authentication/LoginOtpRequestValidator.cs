using FluentValidation;
using OmidBank.AdminPanel.Core.Contracts.Services.Authentication.Request;

namespace OmidBank.AdminPanel.Core.ApplicationService.Validations.Authentication;

public sealed class LoginOtpRequestValidator : AbstractValidator<LoginOtpRequest>
{
    public LoginOtpRequestValidator()
    {
        RuleFor(x => x.OtpTracker).NotEmpty();
        RuleFor(x => x.Code).NotEmpty().MaximumLength(8);
    }
}
