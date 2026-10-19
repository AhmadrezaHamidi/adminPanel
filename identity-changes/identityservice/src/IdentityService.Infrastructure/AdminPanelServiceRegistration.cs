using IdentityService.Application.Authorization;
using IdentityService.Application.Common;
using IdentityService.Application.Contracts.UserManagement;
using IdentityService.Domain.IRepositories;
using IdentityService.Infrastructure.Repositories;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace IdentityService.Infrastructure;

/// <summary>
/// ثبت همهٔ سرویس‌های مدیریت کاربران پنل. در Program.cs:  builder.Services.AddAdminPanelUserManagement(builder.Configuration);
/// Handlerها با اسکن MediatR فعلی پروژه روی اسمبلی Application پیدا می‌شوند.
/// </summary>
public static class AdminPanelServiceRegistration
{
    public static IServiceCollection AddAdminPanelUserManagement(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddHttpContextAccessor();
        services.AddSingleton(TimeProvider.System);

        // مجوز و نشست (کش مجوز در حافظه، نشست در Redis)
        services.AddMemoryCache();
        services.AddScoped<IPermissionProvider, PermissionProvider>();
        services.AddScoped<ICurrentPanelUser, CurrentPanelUserAccessor>();
        services.AddScoped<IPanelSessionStore, RedisPanelSessionStore>();
        services.AddScoped<ILoginAttemptLimiter, RedisLoginAttemptLimiter>();
        services.AddScoped<PanelSessionResolver>();

        // سرویس‌های Application
        services.AddScoped<IPasswordHasher, PasswordHasher>();
        services.AddScoped<ISecurityAudit, SecurityAudit>();
        services.AddScoped<AssignmentResolver>();
        services.AddScoped<LastAdminGuard>();
        services.AddScoped<AccessChangeNotifier>();
        services.AddScoped<RolePermissionsUpdater>();
        services.AddScoped<IPanelUserPersonFactory, DefaultPanelUserPersonFactory>();

        // Repositoryها
        services.AddScoped<IPanelUserRepository, PanelUserRepository>();
        services.AddScoped<IPanelRoleRepository, PanelRoleRepository>();
        services.AddScoped<IPermissionRepository, PermissionRepository>();
        services.AddScoped<IPanelSecurityAuditRepository, PanelSecurityAuditRepository>();
        services.AddScoped<IUserManagementReadRepository, UserManagementReadRepository>();

        // Lookupها
        services.AddScoped<IBranchDirectory, NotConfiguredBranchDirectory>();   // ⚠ D6
        services.AddScoped<ICompanyDirectory, FacilityCompanyDirectory>();
        services.AddHttpClient(FacilityCompanyDirectory.HttpClientName, client =>
        {
            // ⚠ کلیدهای تنظیمات را با appsettings پروژه تطبیق بده
            var baseUrl = configuration["Facility:BaseUrl"];
            if (!string.IsNullOrWhiteSpace(baseUrl)) client.BaseAddress = new Uri(baseUrl.TrimEnd('/') + "/");
            var apiKey = configuration["ApiKeyInternal"];
            if (!string.IsNullOrWhiteSpace(apiKey)) client.DefaultRequestHeaders.Add("X-Api-Key", apiKey);
            client.Timeout = TimeSpan.FromSeconds(5);
        });

        return services;
    }
}
