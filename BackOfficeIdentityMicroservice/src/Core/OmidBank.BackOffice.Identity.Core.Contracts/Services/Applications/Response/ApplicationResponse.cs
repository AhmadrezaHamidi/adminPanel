using OmidBank.BackOffice.Identity.Core.Domain.Applications;

namespace OmidBank.BackOffice.Identity.Core.Contracts.Services.Applications.Response;

public sealed class ApplicationResponse
{
    public Guid Id { get; set; }
    public string ApplicationName { get; set; } = null!;
    public string Title { get; set; } = null!;
    public bool IsActive { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime ModifiedAt { get; set; }

    public static ApplicationResponse From(Application model) => new()
    {
        Id = model.BusinessId,
        ApplicationName = model.Name,
        Title = model.Title,
        IsActive = model.IsActive,
        CreatedAt = model.CreatedAt,
        ModifiedAt = model.ModifiedAt
    };
}
