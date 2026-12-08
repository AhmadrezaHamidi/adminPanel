using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OmidBank.BackOffice.Identity.Infrastructure.EfSqlServer.Entities.PanelUsers;

namespace OmidBank.BackOffice.Identity.Infrastructure.EfSqlServer.Configurations.PanelUsers;

public sealed class PanelUserRoleEntityConfiguration : IEntityTypeConfiguration<PanelUserRoleEntity>
{
    public void Configure(EntityTypeBuilder<PanelUserRoleEntity> builder)
    {
        builder.ToTable("PanelUserRole");
        builder.HasKey(e => e.Id);
        builder.HasIndex(e => new { e.PanelUserId, e.RoleId }).IsUnique();
        builder.HasIndex(e => e.RoleId);
    }
}
