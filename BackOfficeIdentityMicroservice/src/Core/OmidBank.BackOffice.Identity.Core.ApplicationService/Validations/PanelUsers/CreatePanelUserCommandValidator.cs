using FluentValidation;
using OmidBank.AdminPanel.Core.ApplicationService.CQS.PanelUsers;

namespace OmidBank.AdminPanel.Core.ApplicationService.Validations.PanelUsers;

public sealed class CreatePanelUserCommandValidator : AbstractValidator<CreatePanelUserCommand>
{
    public CreatePanelUserCommandValidator()
    {
        RuleFor(x => x.Request).NotNull().SetValidator(new CreatePanelUserRequestValidator());
    }
}
