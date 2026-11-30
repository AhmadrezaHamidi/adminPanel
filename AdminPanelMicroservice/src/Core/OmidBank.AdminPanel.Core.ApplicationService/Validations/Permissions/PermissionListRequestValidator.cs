using FluentValidation;
using OmidBank.AdminPanel.Core.ApplicationService.Validations.Common;
using OmidBank.AdminPanel.Core.Contracts.Services.Permissions.Request;

namespace OmidBank.AdminPanel.Core.ApplicationService.Validations.Permissions;

public sealed class PermissionListRequestValidator : AbstractValidator<PermissionListRequest>
{
    public PermissionListRequestValidator()
    {
        Include(new PagedRequestValidator());
    }
}
