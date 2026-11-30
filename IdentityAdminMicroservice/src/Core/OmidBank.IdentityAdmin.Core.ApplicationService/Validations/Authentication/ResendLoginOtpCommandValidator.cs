using FluentValidation;
using OmidBank.IdentityAdmin.Core.ApplicationService.CQS.Authentication;

namespace OmidBank.IdentityAdmin.Core.ApplicationService.Validations.Authentication;

public sealed class ResendLoginOtpCommandValidator : AbstractValidator<ResendLoginOtpCommand>
{
    public ResendLoginOtpCommandValidator()
    {
        RuleFor(x => x.Request).NotNull().SetValidator(new ResendLoginOtpRequestValidator());
    }
}
