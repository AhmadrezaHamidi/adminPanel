using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OmidBank.AdminPanel.Core.Domain.PanelUsers;
using OmidBank.AdminPanel.Infrastructure.EfSqlServer.Entities.PanelUsers;

namespace OmidBank.AdminPanel.Infrastructure.EfSqlServer.Configurations.PanelUsers;

public sealed class PanelUserPasswordHistoryEntityConfiguration : IEntityTypeConfiguration<PanelUserPasswordHistoryEntity>
{
    public void Configure(EntityTypeBuilder<PanelUserPasswordHistoryEntity> builder)
    {
        builder.ToTable("PanelUserPasswordHistory");
        builder.HasKey(e => e.Id);
        builder.Property(e => e.PasswordHash).IsRequired().HasMaxLength(PasswordHash.MaxLength).IsUnicode(false);
        builder.HasIndex(e => new { e.PanelUserId, e.Position }).IsUnique();
    }
}
