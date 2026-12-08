using FluentValidation;
using OmidBank.AdminPanel.Core.Contracts.Services.Authentication.Request;

namespace OmidBank.AdminPanel.Core.ApplicationService.Validations.Authentication;

public sealed class ResendLoginOtpRequestValidator : AbstractValidator<ResendLoginOtpRequest>
{
    public ResendLoginOtpRequestValidator()
    {
        RuleFor(x => x.OtpTracker).NotEmpty();
    }
}
