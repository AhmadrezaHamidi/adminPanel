using FluentValidation;
using OmidBank.AdminPanel.Core.ApplicationService.CQS.Authentication;

namespace OmidBank.AdminPanel.Core.ApplicationService.Validations.Authentication;

public sealed class LoginCommandValidator : AbstractValidator<LoginCommand>
{
    public LoginCommandValidator()
    {
        RuleFor(x => x.Request).NotNull().SetValidator(new LoginRequestValidator());
    }
}
