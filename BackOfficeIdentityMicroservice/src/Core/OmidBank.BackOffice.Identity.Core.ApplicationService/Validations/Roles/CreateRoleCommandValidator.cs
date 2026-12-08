using FluentValidation;
using OmidBank.BackOffice.Identity.Core.ApplicationService.CQS.Roles;

namespace OmidBank.BackOffice.Identity.Core.ApplicationService.Validations.Roles;

public sealed class CreateRoleCommandValidator : AbstractValidator<CreateRoleCommand>
{
    public CreateRoleCommandValidator()
    {
        RuleFor(x => x.Request).NotNull().SetValidator(new CreateRoleRequestValidator());
    }
}
