// stub: DbContext واقعی پروژه (scaffold) — اینجا فقط برای کامپایل و تست
using IdentityService.Domain.Entity;
using Microsoft.EntityFrameworkCore;

namespace IdentityService.Infrastructure.Contexts;   // namespace واقعی ApplicationDBContext پروژه

public class ApplicationDBContext(DbContextOptions<ApplicationDBContext> options) : DbContext(options)
{
    // همان DbSetهای پروژه که کد فعلی تیم (PanelAccessControlRepository) با آن‌ها کار می‌کند
    public DbSet<PanelMenuEntity> PanelMenu => Set<PanelMenuEntity>();
    public DbSet<RolePanelMenuEntity> RolePanelMenu => Set<RolePanelMenuEntity>();
    public DbSet<RoleEntity> Role => Set<RoleEntity>();
    public DbSet<PanelUserEntity> PanelUser => Set<PanelUserEntity>();
    public DbSet<PanelUserRoleEntity> PanelUserRole => Set<PanelUserRoleEntity>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<PersonEntity>(e => { e.ToTable("Person"); e.HasOne(p => p.PanelUser).WithOne(u => u.Person).HasForeignKey<PanelUserEntity>(u => u.PersonId); });
        modelBuilder.Entity<PanelUserEntity>(e => e.ToTable("PanelUser"));
        modelBuilder.Entity<RoleEntity>(e => e.ToTable("Role"));
        modelBuilder.Entity<PanelUserRoleEntity>(e => e.ToTable("PanelUserRole"));
        modelBuilder.Entity<PanelMenuEntity>(e => { e.ToTable("PanelMenu"); e.HasOne(m => m.Parent).WithMany(m => m.InverseParent).HasForeignKey(m => m.ParentId); });
        modelBuilder.Entity<RolePanelMenuEntity>(e => e.ToTable("RolePanelMenu"));
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(ApplicationDBContext).Assembly);
    }
}
