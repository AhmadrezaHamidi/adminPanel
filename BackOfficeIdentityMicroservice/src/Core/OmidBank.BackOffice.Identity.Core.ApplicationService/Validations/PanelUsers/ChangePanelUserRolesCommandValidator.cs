using FluentValidation;
using OmidBank.BackOffice.Identity.Core.ApplicationService.CQS.PanelUsers;

namespace OmidBank.BackOffice.Identity.Core.ApplicationService.Validations.PanelUsers;

public sealed class ChangePanelUserRolesCommandValidator : AbstractValidator<ChangePanelUserRolesCommand>
{
    public ChangePanelUserRolesCommandValidator()
    {
        RuleFor(x => x.Request).NotNull().SetValidator(new ChangePanelUserRolesRequestValidator());
    }
}
