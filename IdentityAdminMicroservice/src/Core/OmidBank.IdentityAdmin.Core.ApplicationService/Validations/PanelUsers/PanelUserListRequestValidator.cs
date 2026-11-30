using FluentValidation;
using OmidBank.IdentityAdmin.Core.ApplicationService.Validations.Common;
using OmidBank.IdentityAdmin.Core.Contracts.Services.PanelUsers.Request;

namespace OmidBank.IdentityAdmin.Core.ApplicationService.Validations.PanelUsers;

public sealed class PanelUserListRequestValidator : AbstractValidator<PanelUserListRequest>
{
    public PanelUserListRequestValidator()
    {
        Include(new PagedRequestValidator());
    }
}
