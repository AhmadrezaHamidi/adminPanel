namespace OmidBank.BackOffice.Identity.Core.Contracts.Services.Roles.Response;

/// <summary>Detail popup: the row plus its permissions and members.</summary>
public sealed class RoleDetailResponse : RoleResponse
{
    public IReadOnlyList<Guid> PermissionIds { get; set; } = [];

    public IReadOnlyList<string> UserNames { get; set; } = [];
}
