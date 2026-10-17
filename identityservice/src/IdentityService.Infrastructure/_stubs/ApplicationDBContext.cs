// stub: DbContext واقعی پروژه (scaffold) — اینجا فقط برای کامپایل و تست
using IdentityService.Domain.Entity;
using Microsoft.EntityFrameworkCore;

namespace IdentityService.Infrastructure.DBContext;

public class ApplicationDBContext(DbContextOptions<ApplicationDBContext> options) : DbContext(options)
{
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<PersonEntity>(e =>
        {
            e.ToTable("Person");
            e.HasOne(p => p.PanelUser).WithOne(u => u.Person).HasForeignKey<PanelUserEntity>(u => u.PersonId);
            // جداول مشتری (User، PersonDetail، …) در DbContext اصلی نگاشت دارند؛ پنل لازمشان ندارد
            e.Ignore(p => p.Users); e.Ignore(p => p.PersonDetails); e.Ignore(p => p.PersonOpenAccounts); e.Ignore(p => p.PersonTemps);
        });
        modelBuilder.Entity<PanelUserEntity>(e => e.ToTable("PanelUser"));
        modelBuilder.Entity<RoleEntity>(e => e.ToTable("Role"));
        modelBuilder.Entity<PanelUserRoleEntity>(e => e.ToTable("PanelUserRole"));
        modelBuilder.Entity<PanelMenuEntity>(e => { e.ToTable("PanelMenu"); e.HasOne(m => m.Parent).WithMany(m => m.InverseParent).HasForeignKey(m => m.ParentId); });
        modelBuilder.Entity<RolePanelMenuEntity>(e => e.ToTable("RolePanelMenu"));
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(ApplicationDBContext).Assembly);
    }
}
