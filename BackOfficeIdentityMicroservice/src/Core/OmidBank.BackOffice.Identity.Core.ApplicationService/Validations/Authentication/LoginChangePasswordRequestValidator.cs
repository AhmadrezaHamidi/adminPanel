using FluentValidation;
using OmidBank.AdminPanel.Core.Contracts.Services.Authentication.Request;
using OmidBank.AdminPanel.Core.Domain.PanelUsers;

namespace OmidBank.AdminPanel.Core.ApplicationService.Validations.Authentication;

public sealed class LoginChangePasswordRequestValidator : AbstractValidator<LoginChangePasswordRequest>
{
    public LoginChangePasswordRequestValidator()
    {
        RuleFor(x => x.OtpTracker).NotEmpty();
        RuleFor(x => x.NewPassword).NotEmpty().MaximumLength(PlainPassword.MaxLength);
    }
}
