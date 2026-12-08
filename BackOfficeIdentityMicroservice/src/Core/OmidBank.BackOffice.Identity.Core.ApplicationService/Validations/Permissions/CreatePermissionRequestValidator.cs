using FluentValidation;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.Permissions.Request;
using OmidBank.BackOffice.Identity.Core.Domain.Permissions;

namespace OmidBank.BackOffice.Identity.Core.ApplicationService.Validations.Permissions;

public sealed class CreatePermissionRequestValidator : AbstractValidator<CreatePermissionRequest>
{
    public CreatePermissionRequestValidator()
    {
        RuleFor(x => x.Title).NotEmpty().MaximumLength(Permission.TitleMaxLength);
        RuleFor(x => x.Key).MaximumLength(Permission.KeyMaxLength);
        RuleFor(x => x.Description).MaximumLength(Permission.DescriptionMaxLength);
    }
}
