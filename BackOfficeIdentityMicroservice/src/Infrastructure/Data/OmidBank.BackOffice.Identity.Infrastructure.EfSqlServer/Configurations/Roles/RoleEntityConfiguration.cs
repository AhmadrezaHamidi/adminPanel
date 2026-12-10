using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OmidBank.BackOffice.Identity.Infrastructure.EfSqlServer.Configurations.Shared;
using OmidBank.BackOffice.Identity.Infrastructure.EfSqlServer.Entities.Roles;

namespace OmidBank.BackOffice.Identity.Infrastructure.EfSqlServer.Configurations.Roles;

public sealed class RoleEntityConfiguration : IEntityTypeConfiguration<RoleEntity>
{
    public void Configure(EntityTypeBuilder<RoleEntity> builder)
    {
        builder.ToTable("Role");
        builder.HasKey(e => e.Id);
        builder.Property(e => e.Id).ValueGeneratedNever();
        builder.Property(e => e.PersianTitle).IsRequired().HasMaxLength(100);
        builder.Property(e => e.Title).IsRequired().HasMaxLength(100);
        builder.Property(e => e.Description).HasMaxLength(500);
        builder.Property(e => e.RowVersion).IsRowVersion();
        builder.HasIndex(e => new { e.Kind, e.PersianTitle }).IsUnique();
        builder.HasMany(e => e.Permissions)
            .WithOne()
            .HasForeignKey(e => e.RoleId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(e => e.Permissions).AutoInclude();
    }
}
