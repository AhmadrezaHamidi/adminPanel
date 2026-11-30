using FluentValidation;
using OmidBank.IdentityAdmin.Core.ApplicationService.CQS.Roles;

namespace OmidBank.IdentityAdmin.Core.ApplicationService.Validations.Roles;

public sealed class CreateRoleCommandValidator : AbstractValidator<CreateRoleCommand>
{
    public CreateRoleCommandValidator()
    {
        RuleFor(x => x.Request).NotNull().SetValidator(new CreateRoleRequestValidator());
    }
}
