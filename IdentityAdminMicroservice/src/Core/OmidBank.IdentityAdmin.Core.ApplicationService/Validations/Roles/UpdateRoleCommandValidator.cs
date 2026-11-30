using FluentValidation;
using OmidBank.IdentityAdmin.Core.ApplicationService.CQS.Roles;

namespace OmidBank.IdentityAdmin.Core.ApplicationService.Validations.Roles;

public sealed class UpdateRoleCommandValidator : AbstractValidator<UpdateRoleCommand>
{
    public UpdateRoleCommandValidator()
    {
        RuleFor(x => x.Request).NotNull().SetValidator(new UpdateRoleRequestValidator());
    }
}
