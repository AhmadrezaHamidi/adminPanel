using FluentValidation;
using OmidBank.IdentityAdmin.Core.Contracts.Services.PanelUsers.Request;

namespace OmidBank.IdentityAdmin.Core.ApplicationService.Validations.PanelUsers;

public sealed class ChangePanelUserRolesRequestValidator : AbstractValidator<ChangePanelUserRolesRequest>
{
    public ChangePanelUserRolesRequestValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
        RuleFor(x => x.RoleIds).NotEmpty();
        RuleForEach(x => x.RoleIds).NotEmpty();
    }
}
