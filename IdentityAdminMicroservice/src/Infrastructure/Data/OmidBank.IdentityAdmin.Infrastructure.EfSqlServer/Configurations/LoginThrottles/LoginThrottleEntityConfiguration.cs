using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OmidBank.IdentityAdmin.Infrastructure.EfSqlServer.Configurations.Shared;
using OmidBank.IdentityAdmin.Infrastructure.EfSqlServer.Entities.LoginThrottles;

namespace OmidBank.IdentityAdmin.Infrastructure.EfSqlServer.Configurations.LoginThrottles;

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
