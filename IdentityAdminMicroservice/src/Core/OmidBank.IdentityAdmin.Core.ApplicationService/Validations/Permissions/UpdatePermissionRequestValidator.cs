using FluentValidation;
using OmidBank.IdentityAdmin.Core.Contracts.Services.Permissions.Request;
using OmidBank.IdentityAdmin.Core.Domain.Permissions;

namespace OmidBank.IdentityAdmin.Core.ApplicationService.Validations.Permissions;

public sealed class UpdatePermissionRequestValidator : AbstractValidator<UpdatePermissionRequest>
{
    public UpdatePermissionRequestValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
        RuleFor(x => x.Title).NotEmpty().MaximumLength(Permission.TitleMaxLength);
        RuleFor(x => x.Key).MaximumLength(Permission.KeyMaxLength);
        RuleFor(x => x.Description).MaximumLength(Permission.DescriptionMaxLength);
    }
}
