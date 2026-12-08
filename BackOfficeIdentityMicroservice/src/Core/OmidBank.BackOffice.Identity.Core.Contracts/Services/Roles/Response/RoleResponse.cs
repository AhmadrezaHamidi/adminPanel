using OmidBank.BackOffice.Identity.Core.Domain.Roles;

namespace OmidBank.BackOffice.Identity.Core.Contracts.Services.Roles.Response;

/// <summary>Grid row: ردیف، نام، تاریخ ایجاد، کاربر ایجادکننده.</summary>
public class RoleResponse
{
    public Guid Id { get; set; }

    public ERoleKind Kind { get; set; }

    public string PersianTitle { get; set; } = null!;

    public string Title { get; set; } = null!;

    public string? Description { get; set; }

    public ERoleScope Scope { get; set; }

    public ERoleStatus Status { get; set; }

    public Guid? CreatedByUserId { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime ModifiedAt { get; set; }
}
