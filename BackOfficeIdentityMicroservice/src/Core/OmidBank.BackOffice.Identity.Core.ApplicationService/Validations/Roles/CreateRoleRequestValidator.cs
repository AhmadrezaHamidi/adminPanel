using FluentValidation;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.Roles.Request;
using OmidBank.BackOffice.Identity.Core.Domain.PanelUsers;
using OmidBank.BackOffice.Identity.Core.Domain.Roles;

namespace OmidBank.BackOffice.Identity.Core.ApplicationService.Validations.Roles;

public sealed class CreateRoleRequestValidator : AbstractValidator<CreateRoleRequest>
{
    public CreateRoleRequestValidator()
    {
        RuleFor(x => x.Kind).IsInEnum();
        RuleFor(x => x.Scope).IsInEnum();
        RuleFor(x => x.PersianTitle).NotEmpty().MaximumLength(Role.TitleMaxLength);
        RuleFor(x => x.Title).MaximumLength(Role.TitleMaxLength);
        RuleFor(x => x.Description).MaximumLength(Role.DescriptionMaxLength);
        RuleForEach(x => x.PermissionIds).NotEmpty();
        RuleForEach(x => x.UserNames).NotEmpty().MaximumLength(UserName.MaxLength);
    }
}
