using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OmidBank.BackOffice.Identity.Infrastructure.EfSqlServer.Configurations.Shared;
using OmidBank.BackOffice.Identity.Infrastructure.EfSqlServer.Entities.PanelUsers;

namespace OmidBank.BackOffice.Identity.Infrastructure.EfSqlServer.Configurations.PanelUsers;

public sealed class PanelUserEntityConfiguration : IEntityTypeConfiguration<PanelUserEntity>
{
    public void Configure(EntityTypeBuilder<PanelUserEntity> builder)
    {
        builder.ToTable("PanelUser");
        builder.HasKey(e => e.Id);
        builder.Property(e => e.Id).ValueGeneratedNever();
        builder.Property(e => e.UserName).IsRequired().HasMaxLength(50);
        builder.Property(e => e.NormalizedUserName).IsRequired().HasMaxLength(50).IsUnicode(false);
        builder.Property(e => e.FullName).HasMaxLength(100);
        builder.Property(e => e.NationalCode).IsRequired().HasMaxLength(10).IsUnicode(false);
        builder.Property(e => e.Mobile).IsRequired().HasMaxLength(11).IsUnicode(false);
        builder.Property(e => e.Email).HasMaxLength(100);
        builder.Property(e => e.UserCode).HasMaxLength(20).IsUnicode(false);
        builder.Property(e => e.BranchCode).HasMaxLength(50);
        builder.Property(e => e.BranchName).HasMaxLength(100);
        builder.Property(e => e.CompanyId).HasMaxLength(50).IsUnicode(false);
        builder.Property(e => e.PasswordHash).IsRequired().HasMaxLength(100).IsUnicode(false);
        builder.Property(e => e.RowVersion).IsRowVersion();
        builder.HasIndex(e => e.NormalizedUserName).IsUnique();
        builder.HasIndex(e => e.Mobile).IsUnique();
        builder.HasIndex(e => e.NationalCode).IsUnique();
        builder.HasIndex(e => e.Status);
        builder.HasIndex(e => e.ApplicationId);
        builder.HasMany(e => e.Roles)
            .WithOne()
            .HasForeignKey(e => e.PanelUserId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(e => e.Roles).AutoInclude();
        builder.HasMany(e => e.PasswordHistory)
            .WithOne()
            .HasForeignKey(e => e.PanelUserId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(e => e.PasswordHistory).AutoInclude();
    }
}
