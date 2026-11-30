using FluentValidation;
using OmidBank.IdentityAdmin.Core.ApplicationService.CQS.PanelUsers;

namespace OmidBank.IdentityAdmin.Core.ApplicationService.Validations.PanelUsers;

public sealed class ChangePanelUserRolesCommandValidator : AbstractValidator<ChangePanelUserRolesCommand>
{
    public ChangePanelUserRolesCommandValidator()
    {
        RuleFor(x => x.Request).NotNull().SetValidator(new ChangePanelUserRolesRequestValidator());
    }
}
