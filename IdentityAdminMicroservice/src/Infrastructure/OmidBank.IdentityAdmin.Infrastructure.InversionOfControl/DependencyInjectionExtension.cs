using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using OmidBank.IdentityAdmin.Infrastructure.EfSqlServer;
using OmidBank.IdentityAdmin.Infrastructure.Services;

namespace OmidBank.IdentityAdmin.Infrastructure.InversionOfControl;

public static class DependencyInjectionExtension
{
    public static IServiceCollection AddInfrastructureServices(this IServiceCollection services, IConfiguration config)
    {
        services.AddPersistence(config);
        services.AddThirdPartyServices(config);
        return services;
    }
}
