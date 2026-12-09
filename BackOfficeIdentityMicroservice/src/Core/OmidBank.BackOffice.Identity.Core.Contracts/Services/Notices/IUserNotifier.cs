using OmidBank.BackOffice.Identity.Core.Domain.PanelUsers;

namespace OmidBank.BackOffice.Identity.Core.Contracts.Services.Notices;

/// <summary>SMS to the user about his own account (login, password change). Never throws and never blocks the flow.</summary>
public interface IUserNotifier
{
    Task LoginAsync(PanelUser user, CancellationToken ct);

    Task PasswordChangedAsync(PanelUser user, CancellationToken ct);
}
