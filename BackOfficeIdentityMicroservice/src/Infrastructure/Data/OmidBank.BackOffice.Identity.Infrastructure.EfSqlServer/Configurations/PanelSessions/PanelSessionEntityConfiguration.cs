using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OmidBank.BackOffice.Identity.Infrastructure.EfSqlServer.Configurations.Shared;
using OmidBank.BackOffice.Identity.Infrastructure.EfSqlServer.Entities.PanelSessions;

namespace OmidBank.BackOffice.Identity.Infrastructure.EfSqlServer.Configurations.PanelSessions;

public sealed class PanelSessionEntityConfiguration : IEntityTypeConfiguration<PanelSessionEntity>
{
    public void Configure(EntityTypeBuilder<PanelSessionEntity> builder)
    {
        builder.ToTable("PanelSession");
        builder.HasKey(e => e.Id);
        builder.Property(e => e.Id).ValueGeneratedNever();
        builder.Property(e => e.TokenHash).IsRequired().HasMaxLength(64).IsUnicode(false);
        builder.Property(e => e.Device).IsRequired().HasMaxLength(64).IsUnicode(false);
        builder.Property(e => e.IpAddress).HasMaxLength(45).IsUnicode(false);
        builder.Property(e => e.RowVersion).IsRowVersion();
        builder.HasIndex(e => e.TokenHash).IsUnique();
        builder.HasIndex(e => new { e.PanelUserId, e.Status });
    }
}
