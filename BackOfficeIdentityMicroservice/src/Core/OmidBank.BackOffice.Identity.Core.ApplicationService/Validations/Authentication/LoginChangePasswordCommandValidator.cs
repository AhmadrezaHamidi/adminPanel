using FluentValidation;
using OmidBank.AdminPanel.Core.ApplicationService.CQS.Authentication;

namespace OmidBank.AdminPanel.Core.ApplicationService.Validations.Authentication;

public sealed class LoginChangePasswordCommandValidator : AbstractValidator<LoginChangePasswordCommand>
{
    public LoginChangePasswordCommandValidator()
    {
        RuleFor(x => x.Request).NotNull().SetValidator(new LoginChangePasswordRequestValidator());
    }
}
