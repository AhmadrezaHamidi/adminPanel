using FluentValidation;
using OmidBank.BackOffice.Identity.Core.ApplicationService.CQS.PanelUsers;

namespace OmidBank.BackOffice.Identity.Core.ApplicationService.Validations.PanelUsers;

public sealed class ListPanelUsersQueryValidator : AbstractValidator<ListPanelUsersQuery>
{
    public ListPanelUsersQueryValidator()
    {
        RuleFor(x => x.Request).NotNull().SetValidator(new PanelUserListRequestValidator());
    }
}
