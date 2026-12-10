using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OmidBank.BackOffice.Identity.Infrastructure.EfSqlServer.Configurations.Shared;
using OmidBank.BackOffice.Identity.Infrastructure.EfSqlServer.Entities.LoginChallenges;

namespace OmidBank.BackOffice.Identity.Infrastructure.EfSqlServer.Configurations.LoginChallenges;

public sealed class LoginChallengeEntityConfiguration : IEntityTypeConfiguration<LoginChallengeEntity>
{
    public void Configure(EntityTypeBuilder<LoginChallengeEntity> builder)
    {
        builder.ToTable("LoginChallenge");
        builder.HasKey(e => e.Id);
        builder.Property(e => e.Id).ValueGeneratedNever();
        builder.Property(e => e.Mobile).IsRequired().HasMaxLength(11).IsUnicode(false);
        builder.Property(e => e.Device).IsRequired().HasMaxLength(64).IsUnicode(false);
        builder.Property(e => e.CodeHash).HasMaxLength(64).IsUnicode(false);
        builder.Property(e => e.RowVersion).IsRowVersion();
        builder.HasIndex(e => e.ExpiresAt);
    }
}
