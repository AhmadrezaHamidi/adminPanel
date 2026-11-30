using OmidBank.IdentityAdmin.Core.Domain.PanelUsers;

namespace OmidBank.IdentityAdmin.Core.Contracts.DAL.PanelUsers;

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
}
