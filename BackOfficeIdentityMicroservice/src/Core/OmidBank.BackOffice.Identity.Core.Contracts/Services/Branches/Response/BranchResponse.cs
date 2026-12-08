using OmidBank.BackOffice.Identity.Core.Domain.Branches;

namespace OmidBank.BackOffice.Identity.Core.Contracts.Services.Branches.Response;

public sealed class BranchResponse
{
    public Guid Id { get; set; }
    public string Code { get; set; } = null!;
    public string Title { get; set; } = null!;

    /// <summary>برای فیلترها: «001 شعبه مرکزی».</summary>
    public string Display { get; set; } = null!;
    public bool IsActive { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime ModifiedAt { get; set; }

    public static BranchResponse From(Branch model) => new()
    {
        Id = model.BusinessId,
        Code = model.Code.Value,
        Title = model.Title,
        Display = model.Display,
        IsActive = model.IsActive,
        CreatedAt = model.CreatedAt,
        ModifiedAt = model.ModifiedAt
    };
}
