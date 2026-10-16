using IdentityService.Application.Authorization;
using IdentityService.Application.Common;
using IdentityService.Application.Contracts.Authentication;
using IdentityService.Application.Contracts.UserManagement;
using OmidBank.Common.Base.Shared;
using OmidBank.Common.Interface;
using static OmidBank.Common.Enums;

namespace IdentityService.Application.Handler.Admin.UserManagementPanel.CQS.Queries.ResolvePanelSession;

/// <summary>Endpoint داخلی برای Facility: همان قواعد نشست Admin.Api (کاربر فعال، نسخهٔ دسترسی).</summary>
public sealed class ResolvePanelSessionQueryHandler(PanelSessionResolver resolver, IUserManagementReadRepository read)
    : IBaseHandler<ResolvePanelSessionQuery, BaseMessageResponse<PanelSessionDto>>
{
    public async Task<BaseMessageResponse<PanelSessionDto>> Handle(ResolvePanelSessionQuery request, CancellationToken cancellationToken)
    {
        var resolution = await resolver.ResolveAsync(request.Token, cancellationToken);
        if (!resolution.IsValid)
        {
            var response = MessageResponse.GenerateMessageResponse<PanelSessionDto>(EResponseStatusCode.Unauthorized);
            response.Message = resolution.Failure.ToString();
            return response;
        }

        var current = resolution.User!;
        var profile = await read.GetPanelUserAsync(current.Id, cancellationToken);
        var snapshot = current.Permissions.ToSnapshot();

        return UserManagementResult.Ok(new PanelSessionDto(
            current.Id,
            current.UserName,
            profile?.FullName,
            profile?.UserCode,
            profile?.BranchCode,
            profile?.BranchName,
            snapshot.PermissionVersion,
            snapshot.Grants.Select(g => new PanelSessionGrantDto(g.Key, g.Effect, g.ScopeType, g.ScopeId)).ToList()));
    }
}
