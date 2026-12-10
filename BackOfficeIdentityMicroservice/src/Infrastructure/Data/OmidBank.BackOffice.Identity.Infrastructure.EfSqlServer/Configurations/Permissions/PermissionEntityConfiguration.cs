using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OmidBank.BackOffice.Identity.Infrastructure.EfSqlServer.Configurations.Shared;
using OmidBank.BackOffice.Identity.Infrastructure.EfSqlServer.Entities.Permissions;

namespace OmidBank.BackOffice.Identity.Infrastructure.EfSqlServer.Configurations.Permissions;

public sealed class PermissionEntityConfiguration : IEntityTypeConfiguration<PermissionEntity>
{
    public void Configure(EntityTypeBuilder<PermissionEntity> builder)
    {
        builder.ToTable("Permission");
        builder.HasKey(e => e.Id);
        builder.Property(e => e.Id).ValueGeneratedNever();
        builder.Property(e => e.Key).HasMaxLength(100).IsUnicode(false);
        builder.Property(e => e.Title).IsRequired().HasMaxLength(100);
        builder.Property(e => e.EnTitle).HasMaxLength(100);
        builder.Property(e => e.Url).HasMaxLength(200);
        builder.Property(e => e.IconName).HasMaxLength(50).IsUnicode(false);
        builder.Property(e => e.Description).HasMaxLength(500);
        builder.Property(e => e.RowVersion).IsRowVersion();
        builder.HasIndex(e => e.Title).IsUnique();
        builder.HasIndex(e => e.Key).IsUnique().HasFilter("[Key] IS NOT NULL");
        builder.HasIndex(e => e.ParentId);
    }
}
