using FluentValidation;
using OmidBank.IdentityAdmin.Core.ApplicationService.CQS.PanelUsers;

namespace OmidBank.IdentityAdmin.Core.ApplicationService.Validations.PanelUsers;

public sealed class CreatePanelUserCommandValidator : AbstractValidator<CreatePanelUserCommand>
{
    public CreatePanelUserCommandValidator()
    {
        RuleFor(x => x.Request).NotNull().SetValidator(new CreatePanelUserRequestValidator());
    }
}
