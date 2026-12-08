using FluentValidation;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.PanelUsers.Request;
using OmidBank.Common.Validations;

namespace OmidBank.BackOffice.Identity.Core.ApplicationService.Validations.PanelUsers;

public sealed class PanelUserListRequestValidator : AbstractValidator<PanelUserListRequest>
{
    public PanelUserListRequestValidator()
    {
        Include(new PagedRequestValidator());
    }
}
