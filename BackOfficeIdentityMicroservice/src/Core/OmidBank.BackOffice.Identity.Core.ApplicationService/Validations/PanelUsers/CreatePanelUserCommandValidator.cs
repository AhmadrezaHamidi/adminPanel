using FluentValidation;
using OmidBank.BackOffice.Identity.Core.ApplicationService.CQS.PanelUsers;

namespace OmidBank.BackOffice.Identity.Core.ApplicationService.Validations.PanelUsers;

public sealed class CreatePanelUserCommandValidator : AbstractValidator<CreatePanelUserCommand>
{
    public CreatePanelUserCommandValidator()
    {
        RuleFor(x => x.Request).NotNull().SetValidator(new CreatePanelUserRequestValidator());
    }
}
