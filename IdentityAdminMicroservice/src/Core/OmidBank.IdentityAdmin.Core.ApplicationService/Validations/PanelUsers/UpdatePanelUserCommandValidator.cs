using FluentValidation;
using OmidBank.IdentityAdmin.Core.ApplicationService.CQS.PanelUsers;

namespace OmidBank.IdentityAdmin.Core.ApplicationService.Validations.PanelUsers;

public sealed class UpdatePanelUserCommandValidator : AbstractValidator<UpdatePanelUserCommand>
{
    public UpdatePanelUserCommandValidator()
    {
        RuleFor(x => x.Request).NotNull().SetValidator(new UpdatePanelUserRequestValidator());
    }
}
