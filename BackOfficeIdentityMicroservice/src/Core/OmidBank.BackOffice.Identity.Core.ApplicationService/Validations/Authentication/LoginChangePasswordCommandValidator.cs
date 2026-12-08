using FluentValidation;
using OmidBank.BackOffice.Identity.Core.ApplicationService.CQS.Authentication;

namespace OmidBank.BackOffice.Identity.Core.ApplicationService.Validations.Authentication;

public sealed class LoginChangePasswordCommandValidator : AbstractValidator<LoginChangePasswordCommand>
{
    public LoginChangePasswordCommandValidator()
    {
        RuleFor(x => x.Request).NotNull().SetValidator(new LoginChangePasswordRequestValidator());
    }
}
