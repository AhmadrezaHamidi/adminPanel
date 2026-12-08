using FluentValidation;
using OmidBank.BackOffice.Identity.Core.ApplicationService.CQS.Authentication;

namespace OmidBank.BackOffice.Identity.Core.ApplicationService.Validations.Authentication;

public sealed class LoginCommandValidator : AbstractValidator<LoginCommand>
{
    public LoginCommandValidator()
    {
        RuleFor(x => x.Request).NotNull().SetValidator(new LoginRequestValidator());
    }
}
