using FluentValidation;
using OmidBank.IdentityAdmin.Core.ApplicationService.CQS.Permissions;

namespace OmidBank.IdentityAdmin.Core.ApplicationService.Validations.Permissions;

public sealed class ListPermissionsQueryValidator : AbstractValidator<ListPermissionsQuery>
{
    public ListPermissionsQueryValidator()
    {
        RuleFor(x => x.Request).NotNull().SetValidator(new PermissionListRequestValidator());
    }
}
