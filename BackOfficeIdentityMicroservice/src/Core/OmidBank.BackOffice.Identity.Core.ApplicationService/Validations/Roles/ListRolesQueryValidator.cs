using FluentValidation;
using OmidBank.AdminPanel.Core.ApplicationService.CQS.Roles;

namespace OmidBank.AdminPanel.Core.ApplicationService.Validations.Roles;

public sealed class ListRolesQueryValidator : AbstractValidator<ListRolesQuery>
{
    public ListRolesQueryValidator()
    {
        RuleFor(x => x.Request).NotNull().SetValidator(new RoleListRequestValidator());
    }
}
