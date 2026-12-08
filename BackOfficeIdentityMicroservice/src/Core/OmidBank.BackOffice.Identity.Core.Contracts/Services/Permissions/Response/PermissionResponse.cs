using OmidBank.BackOffice.Identity.Core.Domain.Permissions;

namespace OmidBank.BackOffice.Identity.Core.Contracts.Services.Permissions.Response;

public sealed class PermissionResponse
{
    public Guid Id { get; set; }

    public string? Key { get; set; }

    public string Title { get; set; } = null!;

    public string? EnTitle { get; set; }

    public string? Url { get; set; }

    public string? IconName { get; set; }

    public Guid? ParentId { get; set; }

    public string? Description { get; set; }

    public bool IsInternal { get; set; }

    public EPermissionStatus Status { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime ModifiedAt { get; set; }
}
