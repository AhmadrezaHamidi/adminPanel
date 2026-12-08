using FluentValidation;
using OmidBank.AdminPanel.Core.ApplicationService.CQS.Permissions;

namespace OmidBank.AdminPanel.Core.ApplicationService.Validations.Permissions;

public sealed class UpdatePermissionCommandValidator : AbstractValidator<UpdatePermissionCommand>
{
    public UpdatePermissionCommandValidator()
    {
        RuleFor(x => x.Request).NotNull().SetValidator(new UpdatePermissionRequestValidator());
    }
}
