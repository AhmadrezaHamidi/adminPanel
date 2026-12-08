using FluentValidation;
using OmidBank.BackOffice.Identity.Core.ApplicationService.CQS.Permissions;

namespace OmidBank.BackOffice.Identity.Core.ApplicationService.Validations.Permissions;

public sealed class UpdatePermissionCommandValidator : AbstractValidator<UpdatePermissionCommand>
{
    public UpdatePermissionCommandValidator()
    {
        RuleFor(x => x.Request).NotNull().SetValidator(new UpdatePermissionRequestValidator());
    }
}
