using IdentityService.Application.Common;
using IdentityService.Application.Contracts.UserManagement;
using OmidBank.Common.Base.Shared;
using OmidBank.Common.Interface;

namespace IdentityService.Application.Handler.Admin.UserManagementPanel.CQS.Queries.GetPanelUser;

/// <summary>R8 — جزئیات کاربر پنل.</summary>
public sealed class GetPanelUserQueryHandler(IUserManagementReadRepository read)
    : IBaseHandler<GetPanelUserQuery, BaseMessageResponse<PanelUserDetailsDto>>
{
    public async Task<BaseMessageResponse<PanelUserDetailsDto>> Handle(GetPanelUserQuery request, CancellationToken cancellationToken)
    {
        var dto = await read.GetPanelUserAsync(request.Id, cancellationToken);
        return dto is null ? UserManagementResult.NotFound<PanelUserDetailsDto>() : UserManagementResult.Ok(dto);
    }
}
