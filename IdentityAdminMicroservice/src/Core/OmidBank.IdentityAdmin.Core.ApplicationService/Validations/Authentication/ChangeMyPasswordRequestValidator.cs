using FluentValidation;
using OmidBank.IdentityAdmin.Core.Contracts.Services.Authentication.Request;
using OmidBank.IdentityAdmin.Core.Domain.PanelUsers;

namespace OmidBank.IdentityAdmin.Core.ApplicationService.Validations.Authentication;

public sealed class ChangeMyPasswordRequestValidator : AbstractValidator<ChangeMyPasswordRequest>
{
    public ChangeMyPasswordRequestValidator()
    {
        RuleFor(x => x.CurrentPassword).NotEmpty().MaximumLength(PlainPassword.MaxLength);
        RuleFor(x => x.NewPassword).NotEmpty().MaximumLength(PlainPassword.MaxLength);
    }
}
