using FluentValidation;
using OmidBank.BackOffice.Identity.Core.ApplicationService.CQS.Authentication;

namespace OmidBank.BackOffice.Identity.Core.ApplicationService.Validations.Authentication;

public sealed class LoginOtpCommandValidator : AbstractValidator<LoginOtpCommand>
{
    public LoginOtpCommandValidator()
    {
        RuleFor(x => x.Request).NotNull().SetValidator(new LoginOtpRequestValidator());
    }
}
