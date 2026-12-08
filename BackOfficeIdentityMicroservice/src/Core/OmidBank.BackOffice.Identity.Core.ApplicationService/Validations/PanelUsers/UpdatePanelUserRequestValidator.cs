using FluentValidation;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.PanelUsers.Request;
using OmidBank.BackOffice.Identity.Core.Domain.PanelUsers;

namespace OmidBank.BackOffice.Identity.Core.ApplicationService.Validations.PanelUsers;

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
