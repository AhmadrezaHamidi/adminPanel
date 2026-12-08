using FluentValidation;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.PanelUsers.Request;

namespace OmidBank.BackOffice.Identity.Core.ApplicationService.Validations.PanelUsers;

public sealed class ChangePanelUserRolesRequestValidator : AbstractValidator<ChangePanelUserRolesRequest>
{
    public ChangePanelUserRolesRequestValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
        RuleFor(x => x.RoleIds).NotEmpty();
        RuleForEach(x => x.RoleIds).NotEmpty();
    }
}
