using FluentValidation;
using OmidBank.IdentityAdmin.Core.ApplicationService.CQS.PanelUsers;

namespace OmidBank.IdentityAdmin.Core.ApplicationService.Validations.PanelUsers;

public sealed class ListPanelUsersQueryValidator : AbstractValidator<ListPanelUsersQuery>
{
    public ListPanelUsersQueryValidator()
    {
        RuleFor(x => x.Request).NotNull().SetValidator(new PanelUserListRequestValidator());
    }
}
