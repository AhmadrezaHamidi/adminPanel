using System.Reflection;
using FacilityManagement.Application.Handler.Shared;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace FacilityManagement.Application;

/// <summary>
/// ثبت لایهٔ Application (مثل IdentityService.Application.DependencyInjection).
/// Program.cs:  builder.Services.InfrastructureRegisterServices(builder.Configuration).AddApplicationService(builder.Configuration);
/// Handlerها ثبت جدا لازم ندارند (MediatR این اسمبلی را اسکن می‌کند).
/// </summary>
public static class DependencyInjection
{
    public static IServiceCollection AddApplicationService(this IServiceCollection services, IConfiguration? configuration = null)
    {
        services.AddMediatR(cfg =>
        {
            cfg.RegisterServicesFromAssembly(Assembly.GetExecutingAssembly());
            cfg.AddOpenBehavior(typeof(FacilityExceptionBehavior<,>));
        });
        services.AddSingleton(TimeProvider.System);
        services.AddScoped<FacilityHandlerServices>();
        return services;
    }
}
