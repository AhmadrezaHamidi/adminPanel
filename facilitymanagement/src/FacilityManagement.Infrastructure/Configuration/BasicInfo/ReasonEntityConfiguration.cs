using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using static FacilityManagement.Infrastructure.Contexts.FacilityPanelModel;

namespace FacilityManagement.Infrastructure.Configuration.BasicInfo;

public sealed class ReasonEntityConfiguration : IEntityTypeConfiguration<ReasonEntity>
{
    public void Configure(EntityTypeBuilder<ReasonEntity> e)
    {
        e.ToTable("Reasons", Schema);
        e.Property(x => x.Title).HasMaxLength(100).IsRequired();
        // هر دلیل به یک طرح تعلق دارد (فهرست‌های ۱۱ تا ۱۴ فرم طرح)؛ طرحی که دلیل دارد حذف نمی‌شود
        e.HasOne<SchemeEntity>().WithMany().HasForeignKey(x => x.SchemeId).OnDelete(DeleteBehavior.Restrict);
        // کشویی‌ها همیشه با (طرح، نوع) خوانده می‌شوند
        e.HasIndex(x => new { x.SchemeId, x.Type, x.IsActive, x.SortOrder });
        // عنوان تکراری در یک طرح و یک نوع پذیرفته نمی‌شود؛ غیرفعال‌ها بیرون‌اند تا
        // بتوان عنوانی را که قبلاً حذف نرم شده دوباره ساخت.
        e.HasIndex(x => new { x.SchemeId, x.Type, x.Title }).IsUnique().HasFilter("[IsActive] = 1");
    }
}
