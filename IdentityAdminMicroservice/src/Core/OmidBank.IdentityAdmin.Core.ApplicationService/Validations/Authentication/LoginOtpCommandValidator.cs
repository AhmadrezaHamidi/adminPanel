using FluentValidation;
using OmidBank.IdentityAdmin.Core.ApplicationService.CQS.Authentication;

namespace OmidBank.IdentityAdmin.Core.ApplicationService.Validations.Authentication;

public sealed class LoginOtpCommandValidator : AbstractValidator<LoginOtpCommand>
{
    public LoginOtpCommandValidator()
    {
        RuleFor(x => x.Request).NotNull().SetValidator(new LoginOtpRequestValidator());
    }
}
