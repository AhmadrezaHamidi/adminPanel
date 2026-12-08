using FluentValidation;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.Authentication.Request;
using OmidBank.BackOffice.Identity.Core.Domain.PanelUsers;

namespace OmidBank.BackOffice.Identity.Core.ApplicationService.Validations.Authentication;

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
