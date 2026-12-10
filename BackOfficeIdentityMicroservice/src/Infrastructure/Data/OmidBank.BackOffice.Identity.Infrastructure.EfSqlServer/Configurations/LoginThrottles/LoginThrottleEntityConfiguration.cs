using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OmidBank.BackOffice.Identity.Infrastructure.EfSqlServer.Configurations.Shared;
using OmidBank.BackOffice.Identity.Infrastructure.EfSqlServer.Entities.LoginThrottles;

namespace OmidBank.BackOffice.Identity.Infrastructure.EfSqlServer.Configurations.LoginThrottles;

public sealed class LoginThrottleEntityConfiguration : IEntityTypeConfiguration<LoginThrottleEntity>
{
    public void Configure(EntityTypeBuilder<LoginThrottleEntity> builder)
    {
        builder.ToTable("LoginThrottle");
        builder.HasKey(e => e.Id);
        builder.Property(e => e.Id).ValueGeneratedNever();
        builder.Property(e => e.UserName).IsRequired().HasMaxLength(50);
        builder.Property(e => e.RowVersion).IsRowVersion();
        builder.HasIndex(e => e.UserName).IsUnique();
    }
}
