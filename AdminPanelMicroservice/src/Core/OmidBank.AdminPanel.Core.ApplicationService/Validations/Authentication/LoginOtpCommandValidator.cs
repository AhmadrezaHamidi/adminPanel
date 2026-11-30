using FluentValidation;
using OmidBank.AdminPanel.Core.ApplicationService.CQS.Authentication;

namespace OmidBank.AdminPanel.Core.ApplicationService.Validations.Authentication;

public sealed class LoginOtpCommandValidator : AbstractValidator<LoginOtpCommand>
{
    public LoginOtpCommandValidator()
    {
        RuleFor(x => x.Request).NotNull().SetValidator(new LoginOtpRequestValidator());
    }
}
