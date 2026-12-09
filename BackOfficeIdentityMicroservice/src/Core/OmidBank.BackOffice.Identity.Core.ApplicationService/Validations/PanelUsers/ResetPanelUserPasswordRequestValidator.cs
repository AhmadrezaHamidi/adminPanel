using FluentValidation;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.PanelUsers.Request;
using OmidBank.BackOffice.Identity.Core.Domain.PanelUsers;

namespace OmidBank.BackOffice.Identity.Core.ApplicationService.Validations.PanelUsers;

public sealed class ResetPanelUserPasswordRequestValidator : AbstractValidator<ResetPanelUserPasswordRequest>
{
    public ResetPanelUserPasswordRequestValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
        // Review item 7: the server generates the temporary password and sends it by SMS; the admin input is ignored.
        RuleFor(x => x.NewPassword).MaximumLength(PlainPassword.MaxLength);
    }
}
