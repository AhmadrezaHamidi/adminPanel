using FluentValidation;
using OmidBank.BackOffice.Identity.Core.ApplicationService.CQS.Roles;

namespace OmidBank.BackOffice.Identity.Core.ApplicationService.Validations.Roles;

public sealed class UpdateRoleCommandValidator : AbstractValidator<UpdateRoleCommand>
{
    public UpdateRoleCommandValidator()
    {
        RuleFor(x => x.Request).NotNull().SetValidator(new UpdateRoleRequestValidator());
    }
}
