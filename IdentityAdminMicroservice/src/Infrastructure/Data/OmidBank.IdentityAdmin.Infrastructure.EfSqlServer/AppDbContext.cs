using Microsoft.EntityFrameworkCore;
using OmidBank.IdentityAdmin.Infrastructure.EfSqlServer.Configurations.Shared;
using OmidBank.IdentityAdmin.Infrastructure.EfSqlServer.Entities.LoginChallenges;
using OmidBank.IdentityAdmin.Infrastructure.EfSqlServer.Entities.LoginThrottles;
using OmidBank.IdentityAdmin.Infrastructure.EfSqlServer.Entities.PanelSessions;
using OmidBank.IdentityAdmin.Infrastructure.EfSqlServer.Entities.PanelUsers;
using OmidBank.IdentityAdmin.Infrastructure.EfSqlServer.Entities.Permissions;
using OmidBank.IdentityAdmin.Infrastructure.EfSqlServer.Entities.Roles;
using OmidBank.IdentityAdmin.Infrastructure.EfSqlServer.Entities.SecurityEvents;

namespace OmidBank.IdentityAdmin.Infrastructure.EfSqlServer;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<PanelUserEntity> PanelUser { get; set; }
    public DbSet<PanelUserRoleEntity> PanelUserRole { get; set; }

    public DbSet<RoleEntity> Role { get; set; }
    public DbSet<RolePermissionEntity> RolePermission { get; set; }

    public DbSet<PermissionEntity> Permission { get; set; }

    public DbSet<PanelSessionEntity> PanelSession { get; set; }

    public DbSet<LoginChallengeEntity> LoginChallenge { get; set; }

    public DbSet<LoginThrottleEntity> LoginThrottle { get; set; }

    public DbSet<SecurityEventEntity> SecurityEvent { get; set; }

    public override int SaveChanges(bool acceptAllChangesOnSuccess)
    {
        GuardAppendOnly();
        return base.SaveChanges(acceptAllChangesOnSuccess);
    }

    public override Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
    {
        GuardAppendOnly();
        return base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema(DatabaseSchemas.Admin);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
        base.OnModelCreating(modelBuilder);
    }

    /// <summary>Pentest LOG-03: a security event is only ever added (the database trigger refuses the rest too).</summary>
    private void GuardAppendOnly()
    {
        if (ChangeTracker.Entries<SecurityEventEntity>().Any(entry => entry.State is EntityState.Modified or EntityState.Deleted))
            throw new InvalidOperationException("SecurityEvent is append-only: it cannot be changed or deleted.");
    }
}
