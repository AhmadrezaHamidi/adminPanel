using FluentValidation;
using OmidBank.IdentityAdmin.Core.ApplicationService.CQS.Permissions;

namespace OmidBank.IdentityAdmin.Core.ApplicationService.Validations.Permissions;

public sealed class CreatePermissionCommandValidator : AbstractValidator<CreatePermissionCommand>
{
    public CreatePermissionCommandValidator()
    {
        RuleFor(x => x.Request).NotNull().SetValidator(new CreatePermissionRequestValidator());
    }
}
