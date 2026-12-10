using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OmidBank.BackOffice.Identity.Infrastructure.EfSqlServer.Configurations.Shared;
using OmidBank.BackOffice.Identity.Infrastructure.EfSqlServer.Entities.OtpThrottles;

namespace OmidBank.BackOffice.Identity.Infrastructure.EfSqlServer.Configurations.OtpThrottles;

public sealed class OtpThrottleEntityConfiguration : IEntityTypeConfiguration<OtpThrottleEntity>
{
    public void Configure(EntityTypeBuilder<OtpThrottleEntity> builder)
    {
        builder.ToTable("OtpThrottle");
        builder.HasKey(e => e.Id);
        builder.Property(e => e.Id).ValueGeneratedNever();
        builder.Property(e => e.SmsDay).HasColumnType("date");
        builder.Property(e => e.RowVersion).IsRowVersion();
        builder.HasIndex(e => e.PanelUserId).IsUnique();
    }
}
