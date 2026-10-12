using IdentityService.Application.Authorization;
using IdentityService.Application.Common;
using IdentityService.Application.Contracts.Authentication;
using IdentityService.Application.Contracts.UserManagement;
using OmidBank.Common.Base.Shared;
using OmidBank.Common.Interface;

namespace IdentityService.Application.Handler.Admin.UserManagementPanel.CQS.Queries.GetPanelMenu;

/// <summary>
/// R2 — منوی کاربر جاری بر اساس مجوزهای مؤثر لحظه‌ای.
/// جایگزین MainMenuQuery(Token) فعلی که منو را از RolePanelMenu/Claim توکن می‌ساخت
/// و بعد از تغییر دسترسی تا انقضای توکن منوی قدیمی را نشان می‌داد.
/// </summary>
public sealed class GetPanelMenuQueryHandler(ICurrentPanelUser currentUser, IUserManagementReadRepository read)
    : IBaseHandler<GetPanelMenuQuery, BaseMessageResponse<IReadOnlyList<PanelMenuItemDto>>>
{
    public async Task<BaseMessageResponse<IReadOnlyList<PanelMenuItemDto>>> Handle(GetPanelMenuQuery request, CancellationToken cancellationToken)
    {
        var rows = await read.GetActiveMenuRowsAsync(cancellationToken);
        return UserManagementResult.Ok(PanelMenuBuilder.Build(rows, currentUser.Value.Permissions));
    }
}
