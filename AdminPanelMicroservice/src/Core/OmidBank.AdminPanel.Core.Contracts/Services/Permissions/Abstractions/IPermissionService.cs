using OmidBank.Common.Models.Read.Results;
using OmidBank.AdminPanel.Core.Contracts.Services.Common.Models;
using OmidBank.AdminPanel.Core.Contracts.Services.Permissions.Request;
using OmidBank.AdminPanel.Core.Contracts.Services.Permissions.Response;

namespace OmidBank.AdminPanel.Core.Contracts.Services.Permissions.Abstractions;

public interface IPermissionService
{
    Task<Result<PermissionResponse>> Create(CreatePermissionRequest request, CancellationToken ct);

    Task<Result<PermissionResponse>> Update(UpdatePermissionRequest request, CancellationToken ct);

    Task<Result<PermissionResponse>> SetActive(Guid id, bool isActive, CancellationToken ct);

    Task<Result<PermissionResponse>> Get(Guid id, CancellationToken ct);

    Task<Result<PagedResponse<PermissionResponse>>> List(PermissionListRequest request, CancellationToken ct);
}
