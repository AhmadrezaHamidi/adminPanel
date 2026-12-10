using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OmidBank.BackOffice.Identity.Infrastructure.EfSqlServer.Configurations.Shared;
using OmidBank.BackOffice.Identity.Infrastructure.EfSqlServer.Entities.SecurityEvents;

namespace OmidBank.BackOffice.Identity.Infrastructure.EfSqlServer.Configurations.SecurityEvents;

public sealed class SecurityEventEntityConfiguration : IEntityTypeConfiguration<SecurityEventEntity>
{
    public void Configure(EntityTypeBuilder<SecurityEventEntity> builder)
    {
        builder.ToTable("SecurityEvent");
        builder.HasKey(e => e.Id);
        builder.Property(e => e.Id).ValueGeneratedNever();
        builder.Property(e => e.UserName).HasMaxLength(50);
        builder.Property(e => e.IpAddress).HasMaxLength(45).IsUnicode(false);
        builder.Property(e => e.UserAgent).HasMaxLength(256);
        builder.Property(e => e.Path).HasMaxLength(256);
        builder.Property(e => e.Reason).HasMaxLength(500);
        builder.HasIndex(e => e.OccurredAt);
        builder.HasIndex(e => new { e.PanelUserId, e.OccurredAt });
        builder.HasIndex(e => e.Type);
    }
}
