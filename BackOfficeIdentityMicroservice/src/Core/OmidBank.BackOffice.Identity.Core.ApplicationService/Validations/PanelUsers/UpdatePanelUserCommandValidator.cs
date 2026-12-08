using FluentValidation;
using OmidBank.BackOffice.Identity.Core.ApplicationService.CQS.PanelUsers;

namespace OmidBank.BackOffice.Identity.Core.ApplicationService.Validations.PanelUsers;

public sealed class UpdatePanelUserCommandValidator : AbstractValidator<UpdatePanelUserCommand>
{
    public UpdatePanelUserCommandValidator()
    {
        RuleFor(x => x.Request).NotNull().SetValidator(new UpdatePanelUserRequestValidator());
    }
}
