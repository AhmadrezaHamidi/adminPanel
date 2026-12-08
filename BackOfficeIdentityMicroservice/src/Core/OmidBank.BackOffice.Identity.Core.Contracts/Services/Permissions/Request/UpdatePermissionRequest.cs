using OmidBank.Common.Requests;

namespace OmidBank.BackOffice.Identity.Core.Contracts.Services.Permissions.Request;

public record UpdatePermissionRequest : BaseRequest
{
    public Guid Id { get; set; }

    public string? Key { get; set; }

    public string Title { get; set; } = null!;

    public string? EnTitle { get; set; }

    public string? Url { get; set; }

    public string? IconName { get; set; }

    public Guid? ParentId { get; set; }

    public string? Description { get; set; }
}
