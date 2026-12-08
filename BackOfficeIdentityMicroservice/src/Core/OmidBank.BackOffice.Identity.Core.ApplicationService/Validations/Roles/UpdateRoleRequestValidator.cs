using FluentValidation;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.Roles.Request;
using OmidBank.BackOffice.Identity.Core.Domain.PanelUsers;
using OmidBank.BackOffice.Identity.Core.Domain.Roles;

namespace OmidBank.BackOffice.Identity.Core.ApplicationService.Validations.Roles;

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
