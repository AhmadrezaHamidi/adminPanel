using FluentValidation;
using OmidBank.AdminPanel.Core.ApplicationService.CQS.Roles;

namespace OmidBank.AdminPanel.Core.ApplicationService.Validations.Roles;

public sealed class UpdateRoleCommandValidator : AbstractValidator<UpdateRoleCommand>
{
    public UpdateRoleCommandValidator()
    {
        RuleFor(x => x.Request).NotNull().SetValidator(new UpdateRoleRequestValidator());
    }
}
