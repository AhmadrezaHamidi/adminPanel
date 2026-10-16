using IdentityService.Application.Common;
using IdentityService.Application.Contracts.UserManagement;
using OmidBank.Common.Base.Shared;
using OmidBank.Common.Interface;

namespace IdentityService.Application.Handler.Admin.UserManagementPanel.CQS.Queries.GetAccessMatrix;

/// <summary>R8 — ماتریس نقش × مجوز (فقط خواندنی).</summary>
public sealed class GetAccessMatrixQueryHandler(IUserManagementReadRepository read)
    : IBaseHandler<GetAccessMatrixQuery, BaseMessageResponse<AccessMatrixDto>>
{
    public async Task<BaseMessageResponse<AccessMatrixDto>> Handle(GetAccessMatrixQuery request, CancellationToken cancellationToken)
    {
        return UserManagementResult.Ok(await read.GetAccessMatrixAsync(request, cancellationToken));
    }
}
