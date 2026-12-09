using FluentValidation;
using OmidBank.BackOffice.Identity.Core.ApplicationService.CQS.Authentication;
using OmidBank.BackOffice.Identity.Core.Domain.PanelUsers;

namespace OmidBank.BackOffice.Identity.Core.ApplicationService.Validations.Authentication;

public sealed class StepUpCommandValidator : AbstractValidator<StepUpCommand>
{
    public StepUpCommandValidator()
    {
        RuleFor(x => x.Request).NotNull();
        RuleFor(x => x.Request.Password).NotEmpty().MaximumLength(PlainPassword.MaxLength);
    }
}
