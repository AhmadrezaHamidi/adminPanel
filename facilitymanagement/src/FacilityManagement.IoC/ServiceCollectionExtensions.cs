using FacilityManagement.Application;
using FacilityManagement.Application.Authorization;
using FacilityManagement.Common.Authorization;
using FacilityManagement.Infrastructure;
using FacilityManagement.Services.Services;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace FacilityManagement.IoC;

/// <summary>
/// ثبت همهٔ لایه‌های Facility با یک فراخوانی در Program.cs.
///   پنل (Admin.Api):              builder.Services.AddFacilityPanel(builder.Configuration, builder.Environment);
///   داخلی (FacilityManagement.Api): builder.Services.AddFacilityCore(builder.Configuration);
/// </summary>
public static class ServiceCollectionExtensions
{
    /// <summary>
    /// لایه‌ها به همان ترتیب Identity: زیرساخت (DbContext، Minio) ← Application (MediatR) ← Repositoryها (Scrutor).
    /// </summary>
    public static IServiceCollection AddFacilityCore(this IServiceCollection services, IConfiguration configuration)
    {
        services.InfrastructureRegisterServices(configuration).AddApplicationService(configuration);
        DependencyContainer.RegisterServices(services);
        return services;
    }

    /// <summary>
    /// AddFacilityCore + مجوز پنل:
    ///   توکن (کوکی یا Authorization: Bearer) ← Identity Internal/Authorization/Resolve ← PanelAccess ← [RequirePermission]
    ///   FacilityPanel:BypassPermissions = true (فقط خارج از Production) ← BypassPanelAccessProvider به‌جای Identity
    ///   کاربر جاری Handlerها: FacilityCurrentUserAccessor
    /// </summary>
    public static IServiceCollection AddFacilityPanel(this IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services.AddFacilityCore(configuration);
        services.AddIdentityAuthorization(configuration);
        if (BypassPanelAccessProvider.Enabled(configuration, environment))
            services.AddScoped<IPanelAccessProvider, BypassPanelAccessProvider>();   // فقط توسعه/تست: جای Identity
        services.AddScoped<IFacilityCurrentUser, FacilityCurrentUserAccessor>();
        return services;
    }
}
