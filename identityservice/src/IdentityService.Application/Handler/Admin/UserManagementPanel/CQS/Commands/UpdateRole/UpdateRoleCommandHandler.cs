using IdentityService.Application.Authorization;
using IdentityService.Application.Common;
using IdentityService.Application.Contracts.UserManagement;
using IdentityService.Contracts.Transaction;
using IdentityService.Domain.Authorization;
using IdentityService.Domain.Entity;
using IdentityService.Domain.IRepositories;
using OmidBank.Common.Base.Shared;
using OmidBank.Common.Interface;

namespace IdentityService.Application.Handler.Admin.UserManagementPanel.CQS.Commands.UpdateRole;

/// <summary>R4 — ویرایش اطلاعات نقش/گروه (مجوزها جدا).</summary>
public sealed class UpdateRoleCommandHandler(
    IPanelRoleRepository roles,
    IUserManagementReadRepository read,
    ICurrentPanelUser currentUser,
    ISecurityAudit audit,
    IUnitOfWork unitOfWork,
    TimeProvider clock)
    : IBaseHandler<UpdateRoleCommand, BaseMessageResponse<RoleDetailsDto>>
{
    public async Task<BaseMessageResponse<RoleDetailsDto>> Handle(UpdateRoleCommand request, CancellationToken cancellationToken)
    {
        var actorId = currentUser.Value.Id;
        var now = clock.GetUtcNow().UtcDateTime;
        var kind = (int)request.Kind;

        var role = await roles.GetForUpdateAsync(request.Id, kind, cancellationToken);
        if (role is null)
            return UserManagementResult.NotFound<RoleDetailsDto>();

        if (!RowVersionGuard.Matches(role.RowVersion, request.RowVersion))
            return UserManagementResult.Conflict<RoleDetailsDto>(UserManagementResult.ConcurrencyMessage);

        if (await roles.TitleExistsAsync(kind, request.Title.Trim(), role.Id, cancellationToken))
            return UserManagementResult.Conflict<RoleDetailsDto>("نقشی با این نام وجود دارد.");

        var before = new { role.Title, role.PersianTitle, role.Description, role.AllowedScopeType };

        try
        {
            role.UpdateInfo(request.Title, request.PersianTitle, request.Description, actorId, now);
            if (role.AllowedScopeType != request.AllowedScopeType)
                role.ChangeAllowedScopeType(request.AllowedScopeType, actorId, now);
        }
        catch (IdentityDomainException ex)
        {
            return UserManagementResult.FromDomain<RoleDetailsDto>(ex);
        }

        await audit.RecordAsync(SecurityAuditActions.RoleUpdated, "Role", role.Id.ToString(), before,
            new { role.Title, role.PersianTitle, role.Description, role.AllowedScopeType }, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return UserManagementResult.Ok((await read.GetRoleAsync(role.Id, request.Kind, cancellationToken))!);
    }
}
