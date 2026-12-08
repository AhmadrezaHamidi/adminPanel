using FluentValidation;
using OmidBank.BackOffice.Identity.Core.ApplicationService.CQS.Roles;

namespace OmidBank.BackOffice.Identity.Core.ApplicationService.Validations.Roles;

public sealed class ListRolesQueryValidator : AbstractValidator<ListRolesQuery>
{
    public ListRolesQueryValidator()
    {
        RuleFor(x => x.Request).NotNull().SetValidator(new RoleListRequestValidator());
    }
}
