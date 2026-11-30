using FluentValidation;
using OmidBank.IdentityAdmin.Core.ApplicationService.CQS.Roles;

namespace OmidBank.IdentityAdmin.Core.ApplicationService.Validations.Roles;

public sealed class ListRolesQueryValidator : AbstractValidator<ListRolesQuery>
{
    public ListRolesQueryValidator()
    {
        RuleFor(x => x.Request).NotNull().SetValidator(new RoleListRequestValidator());
    }
}
