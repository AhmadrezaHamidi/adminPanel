using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OmidBank.BackOffice.Identity.Core.Domain.AccessReviews;
using OmidBank.BackOffice.Identity.Infrastructure.EfSqlServer.Configurations.Shared;
using OmidBank.BackOffice.Identity.Infrastructure.EfSqlServer.Entities.AccessReviews;

namespace OmidBank.BackOffice.Identity.Infrastructure.EfSqlServer.Configurations.AccessReviews;

public sealed class AccessReviewEntityConfiguration : IEntityTypeConfiguration<AccessReviewEntity>
{
    public void Configure(EntityTypeBuilder<AccessReviewEntity> builder)
    {
        builder.ToTable("AccessReview");
        builder.HasKey(e => e.Id);
        builder.Property(e => e.Id).ValueGeneratedNever();
        builder.Property(e => e.Title).IsRequired().HasMaxLength(AccessReview.TitleMaxLength);
        builder.Property(e => e.RowVersion).IsRowVersion();
        builder.HasIndex(e => new { e.Status, e.Deadline });
        builder.HasMany(e => e.Items)
            .WithOne()
            .HasForeignKey(e => e.AccessReviewId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(e => e.Items).AutoInclude();
    }
}

public sealed class AccessReviewItemEntityConfiguration : IEntityTypeConfiguration<AccessReviewItemEntity>
{
    public void Configure(EntityTypeBuilder<AccessReviewItemEntity> builder)
    {
        builder.ToTable("AccessReviewItem");
        builder.HasKey(e => e.Id);
        builder.HasIndex(e => new { e.AccessReviewId, e.PanelUserId, e.RoleId }).IsUnique();
    }
}
