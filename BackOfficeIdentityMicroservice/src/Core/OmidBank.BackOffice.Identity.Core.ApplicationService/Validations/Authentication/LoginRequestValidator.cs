using FluentValidation;
using OmidBank.AdminPanel.Core.Contracts.Services.Authentication.Request;
using OmidBank.AdminPanel.Core.Domain.PanelUsers;

namespace OmidBank.AdminPanel.Core.ApplicationService.Validations.Authentication;

public sealed class LoginRequestValidator : AbstractValidator<LoginRequest>
{
    public LoginRequestValidator()
    {
        RuleFor(x => x.UserName).NotEmpty().MaximumLength(UserName.MaxLength);
        RuleFor(x => x.Password).NotEmpty().MaximumLength(PlainPassword.MaxLength);
        RuleFor(x => x.CaptchaToken).NotEmpty();
        RuleFor(x => x.CaptchaValue).NotEmpty().MaximumLength(10);
    }
}
