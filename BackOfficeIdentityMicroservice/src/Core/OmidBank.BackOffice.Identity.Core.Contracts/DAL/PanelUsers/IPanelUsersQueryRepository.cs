using OmidBank.BackOffice.Identity.Core.Contracts.Services.PanelUsers.Request;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.PanelUsers.Response;
using OmidBank.Common.Models.Read.Results;

namespace OmidBank.BackOffice.Identity.Core.Contracts.DAL.PanelUsers;

public interface IPanelUsersQueryRepository
{
    Task<PagedResponse<PanelUserResponse>> SearchAsync(PanelUserListRequest request, CancellationToken ct = default);

    /// <summary>
    /// Active users who hold every one of <paramref name="keys"/> (active permissions of active roles through
    /// memberships still valid at <paramref name="now"/>).
    /// </summary>
    Task<IReadOnlyList<Guid>> ActiveHolderIdsAsync(IReadOnlyCollection<string> keys, DateTime now, CancellationToken ct = default);
}
