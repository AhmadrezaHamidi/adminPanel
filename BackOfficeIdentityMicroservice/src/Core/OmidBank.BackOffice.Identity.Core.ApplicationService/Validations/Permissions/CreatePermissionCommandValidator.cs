using FluentValidation;
using OmidBank.AdminPanel.Core.ApplicationService.CQS.Permissions;

namespace OmidBank.AdminPanel.Core.ApplicationService.Validations.Permissions;

public sealed class CreatePermissionCommandValidator : AbstractValidator<CreatePermissionCommand>
{
    public CreatePermissionCommandValidator()
    {
        RuleFor(x => x.Request).NotNull().SetValidator(new CreatePermissionRequestValidator());
    }
}
