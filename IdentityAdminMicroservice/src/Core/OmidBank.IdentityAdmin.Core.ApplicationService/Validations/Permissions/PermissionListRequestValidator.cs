using FluentValidation;
using OmidBank.IdentityAdmin.Core.ApplicationService.Validations.Common;
using OmidBank.IdentityAdmin.Core.Contracts.Services.Permissions.Request;

namespace OmidBank.IdentityAdmin.Core.ApplicationService.Validations.Permissions;

public sealed class PermissionListRequestValidator : AbstractValidator<PermissionListRequest>
{
    public PermissionListRequestValidator()
    {
        Include(new PagedRequestValidator());
    }
}
