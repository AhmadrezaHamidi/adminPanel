using IdentityService.Application.Authorization;
using IdentityService.Application.Common;
using IdentityService.Application.Contracts.UserManagement;
using IdentityService.Contracts.Transaction;
using IdentityService.Domain.Authorization;
using IdentityService.Domain.Entity;
using IdentityService.Domain.IRepositories;
using OmidBank.Common.Base.Shared;
using OmidBank.Common.Interface;

namespace IdentityService.Application.Handler.Admin.UserManagementPanel.CQS.Commands.CreatePanelUser;

/// <summary>
/// تعریف کاربر (نکات تکمیلی سند): نام کاربری، رمز، نام کامل، کد کاربر، نام و کد شعبه، و نقش.
/// دامنهٔ کاربر از نقش می‌آید: شعبهٔ خود کاربر یا شرکت انتخاب‌شده.
/// </summary>
public sealed class CreatePanelUserCommandHandler(
    IPanelUserRepository users,
    AssignmentResolver assignmentResolver,
    IPasswordHasher passwordHasher,
    IPanelUserPersonFactory personFactory,
    IUserManagementReadRepository read,
    ICurrentPanelUser currentUser,
    ISecurityAudit audit,
    IUnitOfWork unitOfWork,
    TimeProvider clock)
    : IBaseHandler<CreatePanelUserCommand, BaseMessageResponse<PanelUserDetailsDto>>
{
    public async Task<BaseMessageResponse<PanelUserDetailsDto>> Handle(CreatePanelUserCommand request, CancellationToken cancellationToken)
    {
        var actor = currentUser.Value;
        var now = clock.GetUtcNow().UtcDateTime;

        if (!actor.Permissions.HasAnywhere(AdminPermissionKeys.UsersAssign))
            return UserManagementResult.Forbidden<PanelUserDetailsDto>("برای تعریف کاربر، مجوز انتساب نقش هم لازم است.");
        if (await users.UserNameExistsAsync(request.UserName, null, cancellationToken))
            return UserManagementResult.Conflict<PanelUserDetailsDto>("این نام کاربری قبلاً ثبت شده است.");
        if (await users.UserCodeExistsAsync(request.UserCode, null, cancellationToken))
            return UserManagementResult.Conflict<PanelUserDetailsDto>("این کد کاربری قبلاً ثبت شده است.");

        var resolved = await assignmentResolver.ResolveAsync(request.Assignments, request.BranchCode, actor.Permissions, [], null, cancellationToken);
        if (resolved.Error is not null)
            return UserManagementResult.Forbidden<PanelUserDetailsDto>(resolved.Error);

        PanelUserEntity user;
        try
        {
            user = PanelUserEntity.Create(0, request.UserName, passwordHasher.Hash(request.Password),
                request.FullName, request.UserCode, request.Email, now);
            user.SetBranch(request.BranchCode, request.BranchName);
            user.Person = personFactory.Create(request.FullName, now);   // ⚠ تصمیم D3
            user.ReplaceRoles(resolved.Roles, resolved.CompanyId);
        }
        catch (IdentityDomainException ex)
        {
            return UserManagementResult.FromDomain<PanelUserDetailsDto>(ex);
        }

        await users.AddAsync(user, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        await audit.RecordAsync(SecurityAuditActions.UserCreated, "PanelUser", user.Id.ToString(), null,
            new
            {
                user.UserName, user.FullName, user.UserCode, user.BranchCode, user.BranchName, user.CompanyId, user.Email,
                RoleIds = resolved.Roles.Select(r => r.Id), Scope = resolved.Scope?.ToString(),
            }, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return UserManagementResult.Ok((await read.GetPanelUserAsync(user.Id, cancellationToken))!);
    }
}
