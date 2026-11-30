using FluentValidation;
using OmidBank.IdentityAdmin.Core.Contracts.Services.Authentication.Request;
using OmidBank.IdentityAdmin.Core.Domain.PanelUsers;

namespace OmidBank.IdentityAdmin.Core.ApplicationService.Validations.Authentication;

public sealed class LoginChangePasswordRequestValidator : AbstractValidator<LoginChangePasswordRequest>
{
    public LoginChangePasswordRequestValidator()
    {
        RuleFor(x => x.OtpTracker).NotEmpty();
        RuleFor(x => x.NewPassword).NotEmpty().MaximumLength(PlainPassword.MaxLength);
    }
}
