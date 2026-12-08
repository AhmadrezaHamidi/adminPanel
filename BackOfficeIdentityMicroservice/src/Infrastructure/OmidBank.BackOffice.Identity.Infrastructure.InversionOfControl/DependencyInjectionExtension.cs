using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using OmidBank.AdminPanel.Infrastructure.EfSqlServer;
using OmidBank.AdminPanel.Infrastructure.Services;

namespace OmidBank.AdminPanel.Infrastructure.InversionOfControl;

public static class DependencyInjectionExtension
{
    public static IServiceCollection AddInfrastructureServices(this IServiceCollection services, IConfiguration config)
    {
        services.AddPersistence(config);
        services.AddThirdPartyServices(config);
        return services;
    }
}
