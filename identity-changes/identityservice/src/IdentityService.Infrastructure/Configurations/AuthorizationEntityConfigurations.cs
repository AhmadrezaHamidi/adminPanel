using IdentityService.Domain.Entity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace IdentityService.Infrastructure.Configurations;

// ─────────────────────────────────────────────────────────────────────────────
// [AdminPanel] نگاشت EF ستون‌ها و جدول‌های جدید پنل. پیکربندی‌های فعلی پروژه
// (PanelUserEntityConfiguration، RoleEntityConfiguration، …) دست‌نخورده‌اند؛ این کلاس‌ها
// فقط ستون‌های جدید را اضافه می‌کنند. اسکریپت متناظر: Database/02 و 03.
// ─────────────────────────────────────────────────────────────────────────────

public sealed class PanelUserAdminPanelConfiguration : IEntityTypeConfiguration<PanelUserEntity>
{
    public void Configure(EntityTypeBuilder<PanelUserEntity> b)
    {
        b.Property(x => x.Email).IsRequired(false);
        b.Property(x => x.FullName).HasMaxLength(60);
        b.Property(x => x.UserCode).HasMaxLength(20).IsUnicode(false);
        b.Property(x => x.BranchCode).HasMaxLength(50);
        b.Property(x => x.BranchName).HasMaxLength(100);
        b.Property(x => x.CompanyId).HasMaxLength(50).IsUnicode(false);
        b.HasIndex(x => x.UserCode, "UX_PanelUser_UserCode").IsUnique().HasFilter("[UserCode] IS NOT NULL");

        b.HasMany(x => x.PanelUserMenus).WithOne(x => x.PanelUser)
            .HasForeignKey(x => x.PanelUserId).OnDelete(DeleteBehavior.Cascade);
    }
}

public sealed class RoleAdminPanelConfiguration : IEntityTypeConfiguration<RoleEntity>
{
    public void Configure(EntityTypeBuilder<RoleEntity> b)
    {
        // پیش‌فرض دیتابیس (0 و 0) در اسکریپت 02 است؛ EF همیشه مقدار را می‌فرستد.
        b.Property(x => x.AllowedScopeType).HasConversion<byte>();
    }
}

public sealed class PanelMenuAdminPanelConfiguration : IEntityTypeConfiguration<PanelMenuEntity>
{
    public void Configure(EntityTypeBuilder<PanelMenuEntity> b)
    {
        b.Property(x => x.PermissionKey).HasMaxLength(150).IsUnicode(false);
        b.HasIndex(x => x.PermissionKey, "UX_PanelMenu_PermissionKey").IsUnique().HasFilter("[PermissionKey] IS NOT NULL");
        b.Ignore(x => x.Kind);
        b.Ignore(x => x.ServiceName);
        b.Ignore(x => x.IsGrantable);
    }
}

public sealed class PanelUserMenuConfiguration : IEntityTypeConfiguration<PanelUserMenuEntity>
{
    public void Configure(EntityTypeBuilder<PanelUserMenuEntity> b)
    {
        b.ToTable("PanelUserMenu");
        b.Property(x => x.Effect).HasConversion<byte>();
        b.Property(x => x.CreatedAt).HasDefaultValueSql("SYSUTCDATETIME()");
        b.HasIndex(x => new { x.PanelUserId, x.PanelMenuId }, "UX_PanelUserMenu_User_Menu").IsUnique();
        b.HasOne(x => x.PanelMenu).WithMany()
            .HasForeignKey(x => x.PanelMenuId).OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class PanelSecurityAuditLogConfiguration : IEntityTypeConfiguration<PanelSecurityAuditLogEntity>
{
    public void Configure(EntityTypeBuilder<PanelSecurityAuditLogEntity> b)
    {
        b.ToTable("PanelSecurityAuditLog");
        b.Property(x => x.Action).HasMaxLength(60).IsUnicode(false).IsRequired();
        b.Property(x => x.TargetType).HasMaxLength(60).IsUnicode(false).IsRequired();
        b.Property(x => x.TargetId).HasMaxLength(50).IsUnicode(false);
        b.Property(x => x.Ip).HasMaxLength(45).IsUnicode(false);
        b.Property(x => x.UserAgent).HasMaxLength(300);
        b.HasIndex(x => x.CreatedAt, "IX_PanelSecurityAuditLog_CreatedAt");
        b.HasIndex(x => new { x.TargetType, x.TargetId }, "IX_PanelSecurityAuditLog_Target");
        b.HasIndex(x => new { x.ActorPanelUserId, x.Action }, "IX_PanelSecurityAuditLog_Actor_Action");
    }
}
