using OmidBank.Common.Data.Abstraction;
using OmidBank.Common.Models.Read.Results;
using OmidBank.IdentityAdmin.Core.ApplicationService.MappingProfiles.Permissions;
using OmidBank.IdentityAdmin.Core.ApplicationService.Services.Common;
using OmidBank.IdentityAdmin.Core.Contracts.DAL;
using OmidBank.IdentityAdmin.Core.Contracts.DAL.Permissions;
using OmidBank.IdentityAdmin.Core.Contracts.Services.Common.Models;
using OmidBank.IdentityAdmin.Core.Contracts.Services.Permissions.Abstractions;
using OmidBank.IdentityAdmin.Core.Contracts.Services.Permissions.Request;
using OmidBank.IdentityAdmin.Core.Contracts.Services.Permissions.Response;
using OmidBank.IdentityAdmin.Core.Domain.Common.Exceptions;
using OmidBank.IdentityAdmin.Core.Domain.Permissions;
using OmidBank.IdentityAdmin.Resource.Globals.Errors;

namespace OmidBank.IdentityAdmin.Core.ApplicationService.Services.Permissions;

/// <summary>
/// Tab «مدیریت دسترسی‌ها». Keys are read on every request (PanelAccessService), so a change applies at once and
/// no session has to end.
/// </summary>
public class PermissionService(
    IPermissionsCommandRepository permissions,
    IPermissionsQueryRepository permissionsQuery,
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

        if (isActive)
            permission.Activate(Now());
        else
            permission.Deactivate(Now());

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
            return Duplicated(IdentityAdminErrorMessages.PermissionTitleDuplicated);

        var normalizedKey = Permission.NormalizeKey(key);
        if (normalizedKey is not null && await permissions.KeyExistsAsync(normalizedKey, exceptId, ct))
            return Duplicated(IdentityAdminErrorMessages.PermissionKeyDuplicated);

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
            return Duplicated(IdentityAdminErrorMessages.PermissionTitleDuplicated);
        }
        catch (ConcurrencyConflictException)
        {
            return ServiceResults.Conflict<PermissionResponse>();
        }

        return ServiceResults.Success(PermissionProfile.ToResponse(permission));
    }

    private DateTime Now() => timeProvider.GetLocalNow().DateTime;

    private static Result<PermissionResponse> NotFound() =>
        ServiceResults.NotFound<PermissionResponse>(IdentityAdminErrorCodes.PermissionNotFound, IdentityAdminErrorMessages.PermissionNotFound);

    private static Result<PermissionResponse> Duplicated(string message) =>
        ServiceResults.Duplicated<PermissionResponse>(IdentityAdminErrorCodes.PermissionDuplicated, message);

    private static Result<PermissionResponse> Failed(BusinessException exception) =>
        ServiceResults.Failed<PermissionResponse>(exception, IdentityAdminErrorCodes.PermissionRejected);
}
