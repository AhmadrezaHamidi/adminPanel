using OmidBank.Common.Data.Abstraction;
using OmidBank.Common.Models.Read.Results;
using OmidBank.AdminPanel.Core.ApplicationService.MappingProfiles.Permissions;
using OmidBank.AdminPanel.Core.ApplicationService.Services.Common;
using OmidBank.AdminPanel.Core.Contracts.DAL;
using OmidBank.AdminPanel.Core.Contracts.DAL.Permissions;
using OmidBank.AdminPanel.Core.DomainService.Permissions;
using OmidBank.AdminPanel.Core.Contracts.Services.Common.Models;
using OmidBank.AdminPanel.Core.Contracts.Services.Permissions.Abstractions;
using OmidBank.AdminPanel.Core.Contracts.Services.Permissions.Request;
using OmidBank.AdminPanel.Core.Contracts.Services.Permissions.Response;
using OmidBank.AdminPanel.Core.Domain.Common.Exceptions;
using OmidBank.AdminPanel.Core.Domain.Permissions;
using OmidBank.AdminPanel.Resource.Globals.Errors;

namespace OmidBank.AdminPanel.Core.ApplicationService.Services.Permissions;

/// <summary>
/// Tab «مدیریت دسترسی‌ها». Keys are read on every request (PanelAccessService), so a change applies at once and
/// no session has to end.
/// </summary>
public class PermissionService(
    IPermissionsCommandRepository permissions,
    IPermissionsQueryRepository permissionsQuery,
    IPermissionHierarchyPolicy hierarchy,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider) : IPermissionService
{
    public async Task<Result<PermissionResponse>> Create(CreatePermissionRequest request, CancellationToken ct)
    {
        try
        {
            var failure = await CheckAsync(request.Title, request.Key, request.ParentId, null, ct);
            if (failure is not null)
                return failure;

            var permission = Permission.Register(request.Key, request.Title, request.EnTitle, request.Url,
                request.IconName, request.ParentId, request.Description, request.IsInternal, request.IsActive, Now());
            await permissions.InsertAsync(permission, ct);
            return await SaveAsync(permission, ct);
        }
        catch (BusinessException exception)
        {
            return Failed(exception);
        }
    }

    public async Task<Result<PermissionResponse>> Update(UpdatePermissionRequest request, CancellationToken ct)
    {
        var permission = await permissions.RetrieveAsync(request.Id, ct);
        if (permission is null)
            return NotFound();

        try
        {
            var failure = await CheckAsync(request.Title, request.Key, request.ParentId, permission.BusinessId, ct);
            if (failure is not null)
                return failure;

            hierarchy.EnsureParentAllowed(permission.BusinessId, request.ParentId,
                await permissions.RetrieveParentsAsync(ct));
            permission.Update(request.Key, request.Title, request.EnTitle, request.Url, request.IconName,
                request.ParentId, request.Description, Now());
            await permissions.UpdateAsync(permission, ct);
            return await SaveAsync(permission, ct);
        }
        catch (BusinessException exception)
        {
            return Failed(exception);
        }
    }

    public async Task<Result<PermissionResponse>> SetActive(Guid id, bool isActive, CancellationToken ct)
    {
        var permission = await permissions.RetrieveAsync(id, ct);
        if (permission is null)
            return NotFound();

        // Domain fix 9: the same status again is not saved.
        var now = Now();
        if (!(isActive ? permission.Activate(now) : permission.Deactivate(now)))
            return ServiceResults.Success(PermissionProfile.ToResponse(permission));

        await permissions.UpdateAsync(permission, ct);
        return await SaveAsync(permission, ct);
    }

    public async Task<Result<PermissionResponse>> Get(Guid id, CancellationToken ct)
    {
        var permission = await permissions.RetrieveAsync(id, ct);
        return permission is null ? NotFound() : ServiceResults.Success(PermissionProfile.ToResponse(permission));
    }

    public async Task<Result<PagedResponse<PermissionResponse>>> List(PermissionListRequest request, CancellationToken ct) =>
        ServiceResults.Success(await permissionsQuery.SearchAsync(request, ct));

    /// <summary>«نام تکراری است…», a duplicated key, or a parent that does not exist.</summary>
    private async Task<Result<PermissionResponse>?> CheckAsync(
        string title,
        string? key,
        Guid? parentId,
        Guid? exceptId,
        CancellationToken ct)
    {
        if (await permissions.TitleExistsAsync(title.Trim(), exceptId, ct))
            return Duplicated(AdminPanelErrorMessages.PermissionTitleDuplicated);

        var normalizedKey = Permission.NormalizeKey(key);
        if (normalizedKey is not null && await permissions.KeyExistsAsync(normalizedKey, exceptId, ct))
            return Duplicated(AdminPanelErrorMessages.PermissionKeyDuplicated);

        if (parentId is { } parent && parent != exceptId && await permissions.RetrieveAsync(parent, ct) is null)
            return NotFound();

        return null;
    }

    private async Task<Result<PermissionResponse>> SaveAsync(Permission permission, CancellationToken ct)
    {
        try
        {
            await unitOfWork.SaveChangesAsync(ct);
        }
        catch (DuplicateRecordException)
        {
            return Duplicated(AdminPanelErrorMessages.PermissionTitleDuplicated);
        }
        catch (ConcurrencyConflictException)
        {
            return ServiceResults.Conflict<PermissionResponse>();
        }

        return ServiceResults.Success(PermissionProfile.ToResponse(permission));
    }

    private DateTime Now() => timeProvider.GetLocalNow().DateTime;

    private static Result<PermissionResponse> NotFound() =>
        ServiceResults.NotFound<PermissionResponse>(AdminPanelErrorCodes.PermissionNotFound, AdminPanelErrorMessages.PermissionNotFound);

    private static Result<PermissionResponse> Duplicated(string message) =>
        ServiceResults.Duplicated<PermissionResponse>(AdminPanelErrorCodes.PermissionDuplicated, message);

    private static Result<PermissionResponse> Failed(BusinessException exception) =>
        ServiceResults.Failed<PermissionResponse>(exception, AdminPanelErrorCodes.PermissionRejected);
}
