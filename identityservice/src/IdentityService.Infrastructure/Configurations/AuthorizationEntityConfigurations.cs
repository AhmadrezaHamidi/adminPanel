using IdentityService.Domain.Entity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace IdentityService.Infrastructure.Configurations;

// لایهٔ Infrastructure (کنار ApplicationDBContext).
// و OnModelCreating دستی است، همین تنظیمات را آنجا اضافه کن.

public sealed class PanelUserConfiguration : IEntityTypeConfiguration<PanelUserEntity>
{
    public void Configure(EntityTypeBuilder<PanelUserEntity> b)
    {
        b.Property(x => x.Email).HasMaxLength(256).IsRequired(false);
        b.Property(x => x.FullName).HasMaxLength(60);
        b.Property(x => x.UserCode).HasMaxLength(20).IsUnicode(false);
        b.Property(x => x.BranchCode).HasMaxLength(50);
        b.Property(x => x.BranchName).HasMaxLength(100);
        b.Property(x => x.PermissionVersion).HasDefaultValue(1);
        b.Property(x => x.RowVersion).IsRowVersion();
        b.HasIndex(x => x.UserName).IsUnique();
        b.HasIndex(x => x.UserCode).IsUnique().HasFilter("[UserCode] IS NOT NULL");

        b.HasMany(x => x.PanelUserPermissions).WithOne(x => x.PanelUser)
            .HasForeignKey(x => x.PanelUserId).OnDelete(DeleteBehavior.Cascade);
    }
}

public sealed class RoleConfiguration : IEntityTypeConfiguration<RoleEntity>
{
    public void Configure(EntityTypeBuilder<RoleEntity> b)
    {
        b.Property(x => x.AllowedScopeType).HasConversion<byte>();
        b.Property(x => x.RowVersion).IsRowVersion();
        b.HasIndex(x => new { x.Kind, x.Title }).IsUnique();

        b.HasMany(x => x.RolePermissions).WithOne(x => x.Role)
            .HasForeignKey(x => x.RoleId).OnDelete(DeleteBehavior.Cascade);
    }
}

public sealed class PanelUserRoleConfiguration : IEntityTypeConfiguration<PanelUserRoleEntity>
{
    public void Configure(EntityTypeBuilder<PanelUserRoleEntity> b)
    {
        b.Ignore(x => x.Scope);
        b.Property(x => x.ScopeType).HasConversion<byte>();
        b.Property(x => x.ScopeId).HasMaxLength(50).IsUnicode(false);
        // کد قدیمی پروژه (IPanelAccessControlRepository) CreatedAt را ست نمی‌کند؛ پیش‌فرض دیتابیس استفاده شود
        b.Property(x => x.CreatedAt).HasDefaultValueSql("SYSUTCDATETIME()");
        b.HasIndex(x => new { x.PanelUserId, x.RoleId, x.ScopeType, x.ScopeId }).IsUnique();
    }
}

public sealed class PermissionConfiguration : IEntityTypeConfiguration<PermissionEntity>
{
    public void Configure(EntityTypeBuilder<PermissionEntity> b)
    {
        b.ToTable("Permission");
        b.Property(x => x.Key).HasMaxLength(150).IsUnicode(false).IsRequired();
        b.Property(x => x.ServiceName).HasMaxLength(30).IsUnicode(false).IsRequired();
        b.Property(x => x.Title).HasMaxLength(150).IsRequired();
        b.Property(x => x.Description).HasMaxLength(500);
        b.Property(x => x.Kind).HasConversion<byte>();
        b.HasIndex(x => x.Key).IsUnique();

        b.HasOne(x => x.Parent).WithMany(x => x.Children)
            .HasForeignKey(x => x.ParentId).OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class RolePermissionConfiguration : IEntityTypeConfiguration<RolePermissionEntity>
{
    public void Configure(EntityTypeBuilder<RolePermissionEntity> b)
    {
        b.ToTable("RolePermission");
        b.HasIndex(x => new { x.RoleId, x.PermissionId }).IsUnique();
        b.HasOne(x => x.Permission).WithMany(x => x.RolePermissions)
            .HasForeignKey(x => x.PermissionId).OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class PanelUserPermissionConfiguration : IEntityTypeConfiguration<PanelUserPermissionEntity>
{
    public void Configure(EntityTypeBuilder<PanelUserPermissionEntity> b)
    {
        b.ToTable("PanelUserPermission");
        b.Ignore(x => x.Scope);
        b.Property(x => x.Effect).HasConversion<byte>();
        b.Property(x => x.ScopeType).HasConversion<byte>();
        b.Property(x => x.ScopeId).HasMaxLength(50).IsUnicode(false);
        b.HasIndex(x => new { x.PanelUserId, x.PermissionId, x.ScopeType, x.ScopeId }).IsUnique();
        b.HasOne(x => x.Permission).WithMany(x => x.PanelUserPermissions)
            .HasForeignKey(x => x.PermissionId).OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class PanelMenuConfiguration : IEntityTypeConfiguration<PanelMenuEntity>
{
    public void Configure(EntityTypeBuilder<PanelMenuEntity> b)
    {
        b.HasOne(x => x.RequiredPermission).WithMany()
            .HasForeignKey(x => x.RequiredPermissionId).OnDelete(DeleteBehavior.Restrict);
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
        b.HasIndex(x => x.EventId).IsUnique();
        b.HasIndex(x => x.CreatedAt);
        b.HasIndex(x => new { x.TargetType, x.TargetId });
    }
}

public sealed class OutboxMessageConfiguration : IEntityTypeConfiguration<OutboxMessageEntity>
{
    public void Configure(EntityTypeBuilder<OutboxMessageEntity> b)
    {
        b.ToTable("OutboxMessage");
        b.Property(x => x.Type).HasMaxLength(60).IsUnicode(false).IsRequired();
        b.Property(x => x.LastError).HasMaxLength(1000);
        b.HasIndex(x => x.EventId).IsUnique();
        b.HasIndex(x => x.ProcessedAt).HasFilter("[ProcessedAt] IS NULL");
    }
}
