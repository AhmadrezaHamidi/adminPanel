using FluentValidation;
using OmidBank.BackOffice.Identity.Core.ApplicationService.CQS.PanelUsers;

namespace OmidBank.BackOffice.Identity.Core.ApplicationService.Validations.PanelUsers;

public sealed class ResetPanelUserPasswordCommandValidator : AbstractValidator<ResetPanelUserPasswordCommand>
{
    public ResetPanelUserPasswordCommandValidator()
    {
        RuleFor(x => x.Request).NotNull().SetValidator(new ResetPanelUserPasswordRequestValidator());
    }
}
