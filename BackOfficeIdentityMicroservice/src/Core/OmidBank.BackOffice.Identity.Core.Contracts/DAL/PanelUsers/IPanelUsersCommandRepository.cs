using OmidBank.BackOffice.Identity.Core.Domain.PanelUsers;

namespace OmidBank.BackOffice.Identity.Core.Contracts.DAL.PanelUsers;

public interface IPanelUsersCommandRepository
{
    Task<PanelUser?> RetrieveAsync(Guid id, CancellationToken ct = default);

    Task<PanelUser?> RetrieveByUserNameAsync(string userName, CancellationToken ct = default);

    Task<IReadOnlyList<PanelUser>> RetrieveByUserNamesAsync(IReadOnlyCollection<string> userNames, CancellationToken ct = default);

    Task<IReadOnlyList<PanelUser>> RetrieveMembersAsync(Guid roleId, CancellationToken ct = default);

    Task<bool> UserNameExistsAsync(string userName, Guid? exceptId = null, CancellationToken ct = default);

    Task<bool> MobileExistsAsync(string mobile, Guid? exceptId = null, CancellationToken ct = default);

    Task<bool> NationalCodeExistsAsync(string nationalCode, Guid? exceptId = null, CancellationToken ct = default);

    Task InsertAsync(PanelUser user, CancellationToken ct = default);

    Task UpdateAsync(PanelUser user, CancellationToken ct = default);

    /// <summary>Active users whose last login (or creation, if never) is at or before <paramref name="lastSeenBefore"/>.</summary>
    Task<IReadOnlyList<PanelUser>> RetrieveDormantAsync(DateTime lastSeenBefore, int take, CancellationToken ct = default);
}
