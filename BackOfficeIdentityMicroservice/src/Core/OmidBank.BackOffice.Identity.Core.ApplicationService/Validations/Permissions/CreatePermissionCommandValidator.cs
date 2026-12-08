using FluentValidation;
using OmidBank.BackOffice.Identity.Core.ApplicationService.CQS.Permissions;

namespace OmidBank.BackOffice.Identity.Core.ApplicationService.Validations.Permissions;

public sealed class CreatePermissionCommandValidator : AbstractValidator<CreatePermissionCommand>
{
    public CreatePermissionCommandValidator()
    {
        RuleFor(x => x.Request).NotNull().SetValidator(new CreatePermissionRequestValidator());
    }
}
