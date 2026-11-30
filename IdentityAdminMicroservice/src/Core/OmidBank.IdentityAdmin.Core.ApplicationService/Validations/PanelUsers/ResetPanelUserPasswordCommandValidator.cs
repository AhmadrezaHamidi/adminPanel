using FluentValidation;
using OmidBank.IdentityAdmin.Core.ApplicationService.CQS.PanelUsers;

namespace OmidBank.IdentityAdmin.Core.ApplicationService.Validations.PanelUsers;

public sealed class ResetPanelUserPasswordCommandValidator : AbstractValidator<ResetPanelUserPasswordCommand>
{
    public ResetPanelUserPasswordCommandValidator()
    {
        RuleFor(x => x.Request).NotNull().SetValidator(new ResetPanelUserPasswordRequestValidator());
    }
}
