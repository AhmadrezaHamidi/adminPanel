using FacilityService.Contracts.Persistence;
using Microsoft.Extensions.DependencyInjection;

namespace FacilityService.Application.Handler.Shared;

/// <summary>
/// ثبت لایهٔ Application پنل. Program.cs:  builder.Services.AddFacilityPanelApplication();
/// اگر پروژه MediatR را از همین اسمبلی ثبت کرده، فقط Behavior و TimeProvider را اضافه کن.
/// </summary>
public static class FacilityPanelApplicationRegistration
{
    public static IServiceCollection AddFacilityPanelApplication(this IServiceCollection services)
    {
        services.AddMediatR(cfg =>
        {
            cfg.RegisterServicesFromAssemblyContaining<FacilityPanelHandlerBase>();
            cfg.AddOpenBehavior(typeof(FacilityExceptionBehavior<,>));
        });
        // Handlerهای رویداد دامین (ChangeLog و ...): هر کلاس IDomainEventHandler<T> خودکار ثبت می‌شود.
        foreach (var type in typeof(FacilityPanelHandlerBase).Assembly.GetTypes().Where(t => t is { IsClass: true, IsAbstract: false }))
            foreach (var contract in type.GetInterfaces().Where(i => i.IsGenericType && i.GetGenericTypeDefinition() == typeof(IDomainEventHandler<>)))
                services.AddScoped(contract, type);
        services.AddSingleton(TimeProvider.System);
        return services;
    }
}
