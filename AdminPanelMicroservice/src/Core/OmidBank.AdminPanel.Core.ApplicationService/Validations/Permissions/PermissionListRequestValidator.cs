using FluentValidation;
using OmidBank.AdminPanel.Core.Contracts.Services.Permissions.Request;
using OmidBank.Common.Validations;

namespace OmidBank.AdminPanel.Core.ApplicationService.Validations.Permissions;

public sealed class PermissionListRequestValidator : AbstractValidator<PermissionListRequest>
{
    public PermissionListRequestValidator()
    {
        Include(new PagedRequestValidator());
    }
}
