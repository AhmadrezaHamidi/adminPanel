using FluentValidation;
using OmidBank.AdminPanel.Core.Contracts.Services.PanelUsers.Request;

namespace OmidBank.AdminPanel.Core.ApplicationService.Validations.PanelUsers;

public sealed class ChangePanelUserRolesRequestValidator : AbstractValidator<ChangePanelUserRolesRequest>
{
    public ChangePanelUserRolesRequestValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
        RuleFor(x => x.RoleIds).NotEmpty();
        RuleForEach(x => x.RoleIds).NotEmpty();
    }
}
