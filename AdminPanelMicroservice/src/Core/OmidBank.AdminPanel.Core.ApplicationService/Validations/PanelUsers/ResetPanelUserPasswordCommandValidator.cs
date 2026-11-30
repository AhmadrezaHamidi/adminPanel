using FluentValidation;
using OmidBank.AdminPanel.Core.ApplicationService.CQS.PanelUsers;

namespace OmidBank.AdminPanel.Core.ApplicationService.Validations.PanelUsers;

public sealed class ResetPanelUserPasswordCommandValidator : AbstractValidator<ResetPanelUserPasswordCommand>
{
    public ResetPanelUserPasswordCommandValidator()
    {
        RuleFor(x => x.Request).NotNull().SetValidator(new ResetPanelUserPasswordRequestValidator());
    }
}
