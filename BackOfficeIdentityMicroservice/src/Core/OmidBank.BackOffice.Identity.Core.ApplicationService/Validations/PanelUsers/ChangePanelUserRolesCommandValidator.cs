using FluentValidation;
using OmidBank.AdminPanel.Core.ApplicationService.CQS.PanelUsers;

namespace OmidBank.AdminPanel.Core.ApplicationService.Validations.PanelUsers;

public sealed class ChangePanelUserRolesCommandValidator : AbstractValidator<ChangePanelUserRolesCommand>
{
    public ChangePanelUserRolesCommandValidator()
    {
        RuleFor(x => x.Request).NotNull().SetValidator(new ChangePanelUserRolesRequestValidator());
    }
}
