using OmidBank.Common.Models.Read.Results;
using OmidBank.AdminPanel.Core.Contracts.Services.Common.Models;
using OmidBank.AdminPanel.Core.Contracts.Services.PanelUsers.Request;
using OmidBank.AdminPanel.Core.Contracts.Services.PanelUsers.Response;

namespace OmidBank.AdminPanel.Core.Contracts.Services.PanelUsers.Abstractions;

public interface IPanelUserService
{
    Task<Result<PanelUserResponse>> Create(CreatePanelUserRequest request, CancellationToken ct);

    Task<Result<PanelUserResponse>> Update(UpdatePanelUserRequest request, CancellationToken ct);

    Task<Result<PanelUserResponse>> ChangeRoles(ChangePanelUserRolesRequest request, CancellationToken ct);

    Task<Result<PanelUserResponse>> SetActive(Guid id, bool isActive, CancellationToken ct);

    Task<Result<PanelUserResponse>> ResetPassword(ResetPanelUserPasswordRequest request, CancellationToken ct);

    /// <summary>«خروج اجباری»: ends every session of the user.</summary>
    Task<Result<int>> RevokeSessions(Guid id, CancellationToken ct);

    Task<Result<PanelUserResponse>> Get(Guid id, CancellationToken ct);

    Task<Result<PagedResponse<PanelUserResponse>>> List(PanelUserListRequest request, CancellationToken ct);

    /// <summary>For the job: suspends active users idle for <paramref name="maxIdle"/>; returns how many.</summary>
    Task<int> SuspendDormantAsync(TimeSpan maxIdle, CancellationToken ct);
}
