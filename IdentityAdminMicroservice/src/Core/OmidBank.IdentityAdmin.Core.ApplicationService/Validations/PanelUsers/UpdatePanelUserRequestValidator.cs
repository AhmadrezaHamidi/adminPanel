using FluentValidation;
using OmidBank.IdentityAdmin.Core.Contracts.Services.PanelUsers.Request;
using OmidBank.IdentityAdmin.Core.Domain.PanelUsers;

namespace OmidBank.IdentityAdmin.Core.ApplicationService.Validations.PanelUsers;

public sealed class UpdatePanelUserRequestValidator : AbstractValidator<UpdatePanelUserRequest>
{
    public UpdatePanelUserRequestValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
        RuleFor(x => x.UserName).MaximumLength(UserName.MaxLength);
        RuleFor(x => x.NationalCode).NotEmpty();
        RuleFor(x => x.MobileNumber).NotEmpty();
    }
}
