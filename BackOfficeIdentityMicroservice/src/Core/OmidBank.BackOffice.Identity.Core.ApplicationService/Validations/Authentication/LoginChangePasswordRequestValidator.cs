using FluentValidation;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.Authentication.Request;
using OmidBank.BackOffice.Identity.Core.Domain.PanelUsers;

namespace OmidBank.BackOffice.Identity.Core.ApplicationService.Validations.Authentication;

public sealed class LoginChangePasswordRequestValidator : AbstractValidator<LoginChangePasswordRequest>
{
    public LoginChangePasswordRequestValidator()
    {
        RuleFor(x => x.OtpTracker).NotEmpty();
        RuleFor(x => x.NewPassword).NotEmpty().MaximumLength(PlainPassword.MaxLength);
    }
}
