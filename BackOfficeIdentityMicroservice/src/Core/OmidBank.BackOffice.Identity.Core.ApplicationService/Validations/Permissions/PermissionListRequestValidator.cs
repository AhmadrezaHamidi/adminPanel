using FluentValidation;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.Permissions.Request;
using OmidBank.Common.Validations;

namespace OmidBank.BackOffice.Identity.Core.ApplicationService.Validations.Permissions;

public sealed class PermissionListRequestValidator : AbstractValidator<PermissionListRequest>
{
    public PermissionListRequestValidator()
    {
        Include(new PagedRequestValidator());
    }
}
