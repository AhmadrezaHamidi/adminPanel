using FluentValidation;
using OmidBank.BackOffice.Identity.Core.ApplicationService.CQS.Authentication;

namespace OmidBank.BackOffice.Identity.Core.ApplicationService.Validations.Authentication;

public sealed class ResendLoginOtpCommandValidator : AbstractValidator<ResendLoginOtpCommand>
{
    public ResendLoginOtpCommandValidator()
    {
        RuleFor(x => x.Request).NotNull().SetValidator(new ResendLoginOtpRequestValidator());
    }
}
