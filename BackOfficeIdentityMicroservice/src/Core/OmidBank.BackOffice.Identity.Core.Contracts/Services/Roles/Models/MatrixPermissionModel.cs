namespace OmidBank.BackOffice.Identity.Core.Contracts.Services.Roles.Models;

public sealed class MatrixPermissionModel
{
    public Guid Id { get; set; }

    public string Title { get; set; } = null!;

    public string? Key { get; set; }
}
