using IdentityService.Application.Common;
using OmidBank.Common.Base.Shared;
using OmidBank.Common.Interface;

namespace IdentityService.Application.Handler.Admin.UserManagementPanel.CQS.Queries.GetRole;

// داخل namespace: CreateRoleCommand، GetRoleQuery و ... هم‌نامِ نوع‌های فایل‌های تیم (UserManagementPanel/*Handlers.cs) هستند
// و using بالای فایل بعد از namespaceهای دربرگیرنده بررسی می‌شود.
using IdentityService.Application.Contracts.UserManagement;

/// <summary>R4 — جزئیات نقش/گروه همراه مجوزها و RowVersion.</summary>
public sealed class GetRoleQueryHandler(IUserManagementReadRepository read)
    : IBaseHandler<GetRoleQuery, BaseMessageResponse<RoleDetailsDto>>
{
    public async Task<BaseMessageResponse<RoleDetailsDto>> Handle(GetRoleQuery request, CancellationToken cancellationToken)
    {
        var dto = await read.GetRoleAsync(request.Id, request.Kind, cancellationToken);
        return dto is null ? UserManagementResult.NotFound<RoleDetailsDto>() : UserManagementResult.Ok(dto);
    }
}
