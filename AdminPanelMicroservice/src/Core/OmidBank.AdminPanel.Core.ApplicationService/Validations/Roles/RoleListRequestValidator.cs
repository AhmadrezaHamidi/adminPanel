using FluentValidation;
using OmidBank.AdminPanel.Core.Contracts.Services.Roles.Request;
using OmidBank.Common.Validations;

namespace OmidBank.AdminPanel.Core.ApplicationService.Validations.Roles;

public sealed class RoleListRequestValidator : AbstractValidator<RoleListRequest>
{
    public RoleListRequestValidator()
    {
        Include(new PagedRequestValidator());
        RuleFor(x => x.Kind).IsInEnum();
    }
}
