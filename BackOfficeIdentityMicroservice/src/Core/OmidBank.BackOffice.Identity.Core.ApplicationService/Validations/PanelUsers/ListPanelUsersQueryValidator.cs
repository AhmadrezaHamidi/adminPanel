using FluentValidation;
using OmidBank.AdminPanel.Core.ApplicationService.CQS.PanelUsers;

namespace OmidBank.AdminPanel.Core.ApplicationService.Validations.PanelUsers;

public sealed class ListPanelUsersQueryValidator : AbstractValidator<ListPanelUsersQuery>
{
    public ListPanelUsersQueryValidator()
    {
        RuleFor(x => x.Request).NotNull().SetValidator(new PanelUserListRequestValidator());
    }
}
