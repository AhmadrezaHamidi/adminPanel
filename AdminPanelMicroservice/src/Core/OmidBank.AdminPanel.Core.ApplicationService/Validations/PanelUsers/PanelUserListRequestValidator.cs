using FluentValidation;
using OmidBank.AdminPanel.Core.Contracts.Services.PanelUsers.Request;
using OmidBank.Common.Validations;

namespace OmidBank.AdminPanel.Core.ApplicationService.Validations.PanelUsers;

public sealed class PanelUserListRequestValidator : AbstractValidator<PanelUserListRequest>
{
    public PanelUserListRequestValidator()
    {
        Include(new PagedRequestValidator());
    }
}
