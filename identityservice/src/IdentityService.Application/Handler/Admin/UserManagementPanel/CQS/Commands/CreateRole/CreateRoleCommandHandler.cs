using IdentityService.Application.Authorization;
using IdentityService.Application.Common;
using IdentityService.Application.Contracts.UserManagement;
using IdentityService.Contracts.Transaction;
using IdentityService.Domain.Authorization;
using IdentityService.Domain.Entity;
using IdentityService.Domain.IRepositories;
using OmidBank.Common.Base.Shared;
using OmidBank.Common.Interface;

namespace IdentityService.Application.Handler.Admin.UserManagementPanel.CQS.Commands.CreateRole;

/// <summary>R4 — ایجاد نقش/گروه با مجوزهای اولیه.</summary>
public sealed class CreateRoleCommandHandler(
    IPanelRoleRepository roles,
    IPermissionRepository permissions,
    IUserManagementReadRepository read,
    ICurrentPanelUser currentUser,
    ISecurityAudit audit,
    IUnitOfWork unitOfWork,
    TimeProvider clock)
    : IBaseHandler<CreateRoleCommand, BaseMessageResponse<RoleDetailsDto>>
{
    public async Task<BaseMessageResponse<RoleDetailsDto>> Handle(CreateRoleCommand request, CancellationToken cancellationToken)
    {
        var actor = currentUser.Value;
        var kind = (int)request.Kind;
        var now = clock.GetUtcNow().UtcDateTime;

        if (await roles.TitleExistsAsync(kind, request.Title.Trim(), null, cancellationToken))
            return UserManagementResult.Conflict<RoleDetailsDto>("نقشی با این نام وجود دارد.");

        var ids = request.PermissionIds.Distinct().ToList();
        var selected = await permissions.GetByIdsAsync(ids, cancellationToken);
        if (selected.Count != ids.Count)
            return UserManagementResult.Invalid<RoleDetailsDto>("بعضی از مجوزهای انتخاب‌شده وجود ندارند.");

        // ضد ارتقا: نقشی نسازد که مجوزی دارد که خودش ندارد
        var notOwned = selected.FirstOrDefault(p => !actor.Permissions.HasAnywhere(p.Key));
        if (notOwned is not null)
            return UserManagementResult.Forbidden<RoleDetailsDto>($"شما مجوز «{notOwned.Title}» را ندارید و نمی‌توانید آن را به نقش بدهید.");

        RoleEntity role;
        try
        {
            role = RoleEntity.Create(kind, request.Title, request.PersianTitle, request.Description,
                request.AllowedScopeType, actor.Id, now);
            role.SetPermissions(selected, actor.Id, now);
        }
        catch (IdentityDomainException ex)
        {
            return UserManagementResult.FromDomain<RoleDetailsDto>(ex);
        }

        await roles.AddAsync(role, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        await audit.RecordAsync(SecurityAuditActions.RoleCreated, "Role", role.Id.ToString(), null,
            new { role.Title, role.PersianTitle, role.Kind, role.AllowedScopeType, PermissionIds = ids }, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return UserManagementResult.Ok((await read.GetRoleAsync(role.Id, request.Kind, cancellationToken))!);
    }
}
