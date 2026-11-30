using FluentValidation;
using OmidBank.IdentityAdmin.Core.ApplicationService.Validations.Common;
using OmidBank.IdentityAdmin.Core.Contracts.Services.Roles.Request;

namespace OmidBank.IdentityAdmin.Core.ApplicationService.Validations.Roles;

public sealed class RoleListRequestValidator : AbstractValidator<RoleListRequest>
{
    public RoleListRequestValidator()
    {
        Include(new PagedRequestValidator());
        RuleFor(x => x.Kind).IsInEnum();
    }
}
