using IdentityService.Domain.Entity.UserManagement.SecurityEvents;

namespace IdentityService.Infrastructure.Configuration;

/// <summary>پنتست WSTG-CONF-12 / LOG-01..05: جدول PanelSecurityEvent (فقط-اضافه، LOG-03).</summary>
public class PanelSecurityEventConfiguration : IEntityTypeConfiguration<PanelSecurityEventEntity>
{
    public const string TableName = "PanelSecurityEvent";
    public const string NoUpdateDeleteTrigger = "TR_PanelSecurityEvent_NoUpdateDelete";

    public void Configure(EntityTypeBuilder<PanelSecurityEventEntity> builder)
    {
        // HasTrigger: EF 8 برای جدول trigger‌دار از OUTPUT بدون INTO استفاده نمی‌کند (وگرنه INSERT خطا می‌دهد)
        builder.ToTable(TableName, t => t.HasTrigger(NoUpdateDeleteTrigger));
        builder.HasKey(e => e.Id);

        builder.Property(e => e.EventType).HasConversion<byte>().IsRequired();
        builder.Property(e => e.Success).IsRequired();
        builder.Property(e => e.UserName).HasMaxLength(PanelSecurityEventEntity.UserNameMaxLength);
        builder.Property(e => e.IpAddress).HasMaxLength(PanelSecurityEventEntity.IpMaxLength).IsUnicode(false);
        builder.Property(e => e.UserAgent).HasMaxLength(PanelSecurityEventEntity.UserAgentMaxLength);
        builder.Property(e => e.Path).HasMaxLength(PanelSecurityEventEntity.PathMaxLength).IsUnicode(false);
        builder.Property(e => e.Reason).HasMaxLength(PanelSecurityEventEntity.ReasonMaxLength);
        builder.Property(e => e.CreatedAt).HasColumnType("datetime").IsRequired();

        // بدون FK به PanelUser: ورود ناموفق با نام کاربری ناموجود هم ثبت می‌شود و حذف کاربر لاگ را پاک نمی‌کند
        builder.HasIndex(e => new { e.PanelUserId, e.CreatedAt }, "IX_PanelSecurityEvent_PanelUserId_CreatedAt");
        builder.HasIndex(e => new { e.EventType, e.CreatedAt }, "IX_PanelSecurityEvent_EventType_CreatedAt");
        builder.HasIndex(e => e.CreatedAt, "IX_PanelSecurityEvent_CreatedAt");
    }
}
