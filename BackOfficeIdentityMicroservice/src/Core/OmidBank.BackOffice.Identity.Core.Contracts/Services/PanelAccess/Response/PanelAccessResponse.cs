using OmidBank.BackOffice.Identity.Core.Domain.Roles;

namespace OmidBank.BackOffice.Identity.Core.Contracts.Services.PanelAccess.Response;

public sealed class PanelAccessResponse
{
    public Guid UserId { get; set; }

    public Guid SessionId { get; set; }

    public string UserName { get; set; } = null!;

    public string? FullName { get; set; }

    public string? UserCode { get; set; }

    public string? BranchCode { get; set; }

    public string? BranchName { get; set; }

    public ERoleScope ScopeType { get; set; }

    /// <summary><c>null</c> for global: everything.</summary>
    public string? ScopeId { get; set; }

    /// <summary>Empty while <see cref="MustChangePassword"/> (pentest WSTG-AUTH-03).</summary>
    public IReadOnlyList<string> Keys { get; set; } = [];

    public bool MustChangePassword { get; set; }

    /// <summary>
    /// Seconds until the session's absolute end (PanelSession.ExpiresAt). Services that cache this answer
    /// (OmidBank.BackOffice.Identity.Client) stop using it then, so a cache never outlives the session. Seconds, not a
    /// date, so the services' time zone does not matter.
    /// </summary>
    public int SessionExpiresInSeconds { get; set; }

    /// <summary>Seconds the step-up stays valid; 0 = none, ask for the password before sensitive actions.</summary>
    public int StepUpExpiresInSeconds { get; set; }
}
