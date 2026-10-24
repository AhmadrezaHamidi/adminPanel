using System.Reflection;
using FacilityManagement.Application.Authorization;
using FacilityManagement.Application.Handler.Shared;
using FacilityManagement.Contracts.Transaction;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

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
        // Handlerهای رویداد دامین (ChangeLog و ...): هر کلاس IDomainEventHandler<T> خودکار ثبت می‌شود.
        foreach (var type in Assembly.GetExecutingAssembly().GetTypes().Where(t => t.IsClass && !t.IsAbstract))
            foreach (var contract in type.GetInterfaces().Where(i => i.IsGenericType && i.GetGenericTypeDefinition() == typeof(IDomainEventHandler<>)))
                services.AddScoped(contract, type);
        services.AddSingleton(TimeProvider.System);
        services.AddScoped<FacilityHandlerServices>();

        // پیش‌فرض برای میزبانی که کاربر پنل ندارد (FacilityManagement.Api ِ داخلی)؛ بدون این، اعتبارسنجی DI در Development
        // روی FacilityHandlerServices خطا می‌دهد و برنامه بالا نمی‌آید. AddFacilityPanel (IoC) بعد از این، FacilityCurrentUserAccessor را ثبت می‌کند.
        services.TryAddScoped<IFacilityCurrentUser, NoPanelUser>();
        return services;
    }

    /// <summary>کاربر پنل در این میزبان وجود ندارد؛ فقط اگر Handlerی ِ پنل اشتباهی صدا زده شود خطا می‌دهد.</summary>
    private sealed class NoPanelUser : IFacilityCurrentUser
    {
        public FacilityPanelUser Value =>
            throw new InvalidOperationException("این میزبان کاربر پنل ندارد؛ Endpointهای پنل در Admin.Api هستند.");
    }
}
