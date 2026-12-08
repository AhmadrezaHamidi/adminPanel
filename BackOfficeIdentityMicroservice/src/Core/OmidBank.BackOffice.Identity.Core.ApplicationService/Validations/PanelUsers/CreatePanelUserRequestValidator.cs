using FluentValidation;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.PanelUsers.Request;
using OmidBank.BackOffice.Identity.Core.Domain.PanelUsers;

namespace OmidBank.BackOffice.Identity.Core.ApplicationService.Validations.PanelUsers;

/// <summary>Shape only; the domain value objects check the formats (user name, national code, mobile, password).</summary>
public sealed class CreatePanelUserRequestValidator : AbstractValidator<CreatePanelUserRequest>
{
    public CreatePanelUserRequestValidator()
    {
        RuleFor(x => x.UserName).NotEmpty().MaximumLength(UserName.MaxLength);
        RuleFor(x => x.NationalCode).NotEmpty();
        RuleFor(x => x.MobileNumber).NotEmpty();
        RuleFor(x => x.Password).NotEmpty().MaximumLength(PlainPassword.MaxLength);
        RuleFor(x => x.RoleIds).NotEmpty();
        RuleForEach(x => x.RoleIds).NotEmpty();
    }
}
