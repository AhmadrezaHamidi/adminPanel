using FluentValidation;
using OmidBank.AdminPanel.Core.Contracts.Services.PanelUsers.Request;
using OmidBank.AdminPanel.Core.Domain.PanelUsers;

namespace OmidBank.AdminPanel.Core.ApplicationService.Validations.PanelUsers;

public sealed class ResetPanelUserPasswordRequestValidator : AbstractValidator<ResetPanelUserPasswordRequest>
{
    public ResetPanelUserPasswordRequestValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
        RuleFor(x => x.NewPassword).NotEmpty().MaximumLength(PlainPassword.MaxLength);
    }
}
