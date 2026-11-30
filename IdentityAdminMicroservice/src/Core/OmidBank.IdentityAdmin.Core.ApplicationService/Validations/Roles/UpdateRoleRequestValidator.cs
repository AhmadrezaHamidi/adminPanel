using FluentValidation;
using OmidBank.IdentityAdmin.Core.Contracts.Services.Roles.Request;
using OmidBank.IdentityAdmin.Core.Domain.PanelUsers;
using OmidBank.IdentityAdmin.Core.Domain.Roles;

namespace OmidBank.IdentityAdmin.Core.ApplicationService.Validations.Roles;

public sealed class UpdateRoleRequestValidator : AbstractValidator<UpdateRoleRequest>
{
    public UpdateRoleRequestValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
        RuleFor(x => x.PersianTitle).NotEmpty().MaximumLength(Role.TitleMaxLength);
        RuleFor(x => x.Title).MaximumLength(Role.TitleMaxLength);
        RuleFor(x => x.Description).MaximumLength(Role.DescriptionMaxLength);
        RuleForEach(x => x.PermissionIds).NotEmpty();
        RuleForEach(x => x.UserNames).NotEmpty().MaximumLength(UserName.MaxLength);
    }
}
