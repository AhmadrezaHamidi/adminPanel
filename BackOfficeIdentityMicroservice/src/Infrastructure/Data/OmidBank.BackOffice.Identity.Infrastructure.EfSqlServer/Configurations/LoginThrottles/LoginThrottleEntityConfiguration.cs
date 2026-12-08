using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OmidBank.AdminPanel.Infrastructure.EfSqlServer.Configurations.Shared;
using OmidBank.AdminPanel.Infrastructure.EfSqlServer.Entities.LoginThrottles;

namespace OmidBank.AdminPanel.Infrastructure.EfSqlServer.Configurations.LoginThrottles;

public sealed class LoginThrottleEntityConfiguration : IEntityTypeConfiguration<LoginThrottleEntity>
{
    public void Configure(EntityTypeBuilder<LoginThrottleEntity> builder)
    {
        builder.ToTable("LoginThrottle");
        builder.HasKey(e => e.Id);
        builder.HasBusinessId();
        builder.Property(e => e.UserName).IsRequired().HasMaxLength(50);
        builder.Property(e => e.RowVersion).IsRowVersion();
        builder.HasIndex(e => e.UserName).IsUnique();
    }
}
