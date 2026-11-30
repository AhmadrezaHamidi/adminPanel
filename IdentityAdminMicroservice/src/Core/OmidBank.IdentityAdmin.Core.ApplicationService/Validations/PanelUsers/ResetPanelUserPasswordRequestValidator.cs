using FluentValidation;
using OmidBank.IdentityAdmin.Core.Contracts.Services.PanelUsers.Request;
using OmidBank.IdentityAdmin.Core.Domain.PanelUsers;

namespace OmidBank.IdentityAdmin.Core.ApplicationService.Validations.PanelUsers;

public sealed class ResetPanelUserPasswordRequestValidator : AbstractValidator<ResetPanelUserPasswordRequest>
{
    public ResetPanelUserPasswordRequestValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
        RuleFor(x => x.NewPassword).NotEmpty().MaximumLength(PlainPassword.MaxLength);
    }
}
