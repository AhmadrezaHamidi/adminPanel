namespace OmidBank.BackOffice.Identity.Infrastructure.EfSqlServer.Entities.PanelUsers;

public class PanelUserEntity : IHasBusinessId
{
    public long Id { get; set; }
    public Guid BusinessId { get; set; }
    public string UserName { get; set; } = default!;
    public string NormalizedUserName { get; set; } = default!;
    public string? FullName { get; set; }
    public string NationalCode { get; set; } = default!;
    public string Mobile { get; set; } = default!;
    public string? Email { get; set; }
    public string? UserCode { get; set; }
    public string? BranchCode { get; set; }
    public string? BranchName { get; set; }
    public string? CompanyId { get; set; }
    public string PasswordHash { get; set; } = default!;
    public bool MustChangePassword { get; set; }
    public DateTime? PasswordChangedAt { get; set; }
    public DateTime? TemporaryPasswordExpiresAt { get; set; }
    public DateTime? IdentityChangedAt { get; set; }
    public Guid? IdentityChangedBy { get; set; }
    public DateTime? LastLoginAt { get; set; }
    public int Status { get; set; }
    public Guid? ApplicationId { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime ModifiedAt { get; set; }
    public byte[] RowVersion { get; set; } = default!;
    public List<PanelUserRoleEntity> Roles { get; set; } = [];
    public List<PanelUserPasswordHistoryEntity> PasswordHistory { get; set; } = [];
}
