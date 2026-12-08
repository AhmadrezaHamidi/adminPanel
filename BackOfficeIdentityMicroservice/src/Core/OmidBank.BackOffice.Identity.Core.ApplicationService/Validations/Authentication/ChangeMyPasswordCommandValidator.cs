using FluentValidation;
using OmidBank.AdminPanel.Core.ApplicationService.CQS.Authentication;

namespace OmidBank.AdminPanel.Core.ApplicationService.Validations.Authentication;

public sealed class ChangeMyPasswordCommandValidator : AbstractValidator<ChangeMyPasswordCommand>
{
    public ChangeMyPasswordCommandValidator()
    {
        RuleFor(x => x.Request).NotNull().SetValidator(new ChangeMyPasswordRequestValidator());
    }
}
