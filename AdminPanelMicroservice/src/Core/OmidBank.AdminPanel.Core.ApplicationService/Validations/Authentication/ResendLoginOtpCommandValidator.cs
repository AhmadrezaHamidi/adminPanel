using FluentValidation;
using OmidBank.AdminPanel.Core.ApplicationService.CQS.Authentication;

namespace OmidBank.AdminPanel.Core.ApplicationService.Validations.Authentication;

public sealed class ResendLoginOtpCommandValidator : AbstractValidator<ResendLoginOtpCommand>
{
    public ResendLoginOtpCommandValidator()
    {
        RuleFor(x => x.Request).NotNull().SetValidator(new ResendLoginOtpRequestValidator());
    }
}
