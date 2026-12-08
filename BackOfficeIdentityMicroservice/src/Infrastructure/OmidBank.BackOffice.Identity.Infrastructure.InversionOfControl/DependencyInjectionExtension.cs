using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using OmidBank.BackOffice.Identity.Infrastructure.EfSqlServer;
using OmidBank.BackOffice.Identity.Infrastructure.Services;

namespace OmidBank.BackOffice.Identity.Infrastructure.InversionOfControl;

public static class DependencyInjectionExtension
{
    public static IServiceCollection AddInfrastructureServices(this IServiceCollection services, IConfiguration config)
    {
        services.AddPersistence(config);
        services.AddThirdPartyServices(config);
        return services;
    }
}
