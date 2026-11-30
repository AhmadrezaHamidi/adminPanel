using FluentValidation;
using OmidBank.IdentityAdmin.Core.ApplicationService.CQS.Authentication;

namespace OmidBank.IdentityAdmin.Core.ApplicationService.Validations.Authentication;

public sealed class ChangeMyPasswordCommandValidator : AbstractValidator<ChangeMyPasswordCommand>
{
    public ChangeMyPasswordCommandValidator()
    {
        RuleFor(x => x.Request).NotNull().SetValidator(new ChangeMyPasswordRequestValidator());
    }
}
