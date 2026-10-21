using FacilityManagement.Infrastructure.Repositories;
using Microsoft.Extensions.DependencyInjection;

namespace FacilityManagement.IoC;

/// <summary>
/// ثبت Repositoryها (مثل IdentityService.IoC.DependencyContainer):
/// همهٔ کلاس‌های namespace ِ FacilityManagement.Infrastructure.Repositories و زیرشاخه‌ها (نشانگر: BaseRepository) Scoped و با Interfaceشان؛
/// EfUnitOfWork (Repositories/Transactions) هم همین‌جا به IUnitOfWork ثبت می‌شود.
/// Program.cs:  DependencyContainer.RegisterServices(builder.Services);
/// </summary>
public static class DependencyContainer
{
    public static void RegisterServices(IServiceCollection services)
    {
        services.Scan(scan => scan
            .FromAssemblyOf<BaseRepository>()
            .AddClasses(classes => classes.InNamespaces(typeof(BaseRepository).Namespace!))
            .AsSelfWithInterfaces()
            .WithScopedLifetime());
    }
}
