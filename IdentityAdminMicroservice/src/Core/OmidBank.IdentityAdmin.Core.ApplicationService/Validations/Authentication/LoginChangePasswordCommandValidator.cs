using FluentValidation;
using OmidBank.IdentityAdmin.Core.ApplicationService.CQS.Authentication;

namespace OmidBank.IdentityAdmin.Core.ApplicationService.Validations.Authentication;

public sealed class LoginChangePasswordCommandValidator : AbstractValidator<LoginChangePasswordCommand>
{
    public LoginChangePasswordCommandValidator()
    {
        RuleFor(x => x.Request).NotNull().SetValidator(new LoginChangePasswordRequestValidator());
    }
}
