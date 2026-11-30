using FluentValidation;
using OmidBank.AdminPanel.Core.Contracts.Services.Permissions.Request;
using OmidBank.AdminPanel.Core.Domain.Permissions;

namespace OmidBank.AdminPanel.Core.ApplicationService.Validations.Permissions;

public sealed class CreatePermissionRequestValidator : AbstractValidator<CreatePermissionRequest>
{
    public CreatePermissionRequestValidator()
    {
        RuleFor(x => x.Title).NotEmpty().MaximumLength(Permission.TitleMaxLength);
        RuleFor(x => x.Key).MaximumLength(Permission.KeyMaxLength);
        RuleFor(x => x.Description).MaximumLength(Permission.DescriptionMaxLength);
    }
}
