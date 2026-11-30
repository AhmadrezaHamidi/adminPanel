using FluentValidation;
using OmidBank.IdentityAdmin.Core.ApplicationService.CQS.Permissions;

namespace OmidBank.IdentityAdmin.Core.ApplicationService.Validations.Permissions;

public sealed class UpdatePermissionCommandValidator : AbstractValidator<UpdatePermissionCommand>
{
    public UpdatePermissionCommandValidator()
    {
        RuleFor(x => x.Request).NotNull().SetValidator(new UpdatePermissionRequestValidator());
    }
}
