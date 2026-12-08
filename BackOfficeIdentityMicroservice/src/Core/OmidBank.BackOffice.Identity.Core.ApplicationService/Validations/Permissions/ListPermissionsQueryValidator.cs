using FluentValidation;
using OmidBank.BackOffice.Identity.Core.ApplicationService.CQS.Permissions;

namespace OmidBank.BackOffice.Identity.Core.ApplicationService.Validations.Permissions;

public sealed class ListPermissionsQueryValidator : AbstractValidator<ListPermissionsQuery>
{
    public ListPermissionsQueryValidator()
    {
        RuleFor(x => x.Request).NotNull().SetValidator(new PermissionListRequestValidator());
    }
}
