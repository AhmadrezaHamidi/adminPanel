using OmidBank.Common.Requests;

namespace OmidBank.BackOffice.Identity.Core.Contracts.Services.Permissions.Request;

public record CreatePermissionRequest : BaseRequest
{
    /// <summary>Endpoint key, e.g. <c>admin.users.read</c> (ActionName of the old PanelMenu).</summary>
    public string? Key { get; set; }

    public string Title { get; set; } = null!;

    public string? EnTitle { get; set; }

    public string? Url { get; set; }

    public string? IconName { get; set; }

    public Guid? ParentId { get; set; }

    public string? Description { get; set; }

    public bool IsInternal { get; set; }

    public bool IsActive { get; set; } = true;
}
