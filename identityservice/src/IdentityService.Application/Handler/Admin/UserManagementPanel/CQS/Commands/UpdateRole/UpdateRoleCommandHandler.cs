using IdentityService.Application.Authorization;
using IdentityService.Application.Common;
using IdentityService.Contracts.Transaction;
using IdentityService.Domain.Authorization;
using IdentityService.Domain.Entity;
using IdentityService.Domain.IRepositories;
using OmidBank.Common.Base.Shared;
using OmidBank.Common.Interface;

namespace IdentityService.Application.Handler.Admin.UserManagementPanel.CQS.Commands.UpdateRole;

// داخل namespace: CreateRoleCommand، GetRoleQuery و ... هم‌نامِ نوع‌های فایل‌های تیم (UserManagementPanel/*Handlers.cs) هستند
// و using بالای فایل بعد از namespaceهای دربرگیرنده بررسی می‌شود.
using IdentityService.Application.Contracts.UserManagement;

/// <summary>ویرایش اطلاعات نقش یا گروه. دامنهٔ نقش سیستمی یا نقشی که به کاربری داده شده عوض نمی‌شود.</summary>
public sealed class UpdateRoleCommandHandler(
    IPanelRoleRepository roles,
    IUserManagementReadRepository read,
    ISecurityAudit audit,
    IUnitOfWork unitOfWork)
    : IBaseHandler<UpdateRoleCommand, BaseMessageResponse<RoleDetailsDto>>
{
    public async Task<BaseMessageResponse<RoleDetailsDto>> Handle(UpdateRoleCommand request, CancellationToken cancellationToken)
    {
        var kind = (int)request.Kind;
        var role = await roles.GetForUpdateAsync(request.Id, kind, cancellationToken);
        if (role is null)
            return UserManagementResult.NotFound<RoleDetailsDto>();
        if (await roles.TitleExistsAsync(kind, request.Title.Trim(), role.Id, cancellationToken))
            return UserManagementResult.Conflict<RoleDetailsDto>("نقشی با این نام وجود دارد.");

        var before = new { role.Title, role.PersianTitle, role.Description, role.AllowedScopeType };
        try
        {
            role.UpdateInfo(request.Title, request.PersianTitle, request.Description);
            role.ChangeAllowedScopeType(request.AllowedScopeType);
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
