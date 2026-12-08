using FluentValidation;
using OmidBank.AdminPanel.Core.ApplicationService.CQS.Roles;

namespace OmidBank.AdminPanel.Core.ApplicationService.Validations.Roles;

public sealed class CreateRoleCommandValidator : AbstractValidator<CreateRoleCommand>
{
    public CreateRoleCommandValidator()
    {
        RuleFor(x => x.Request).NotNull().SetValidator(new CreateRoleRequestValidator());
    }
}
