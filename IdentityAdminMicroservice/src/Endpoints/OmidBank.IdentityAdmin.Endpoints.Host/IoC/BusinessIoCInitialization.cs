using OmidBank.IdentityAdmin.Core.ApplicationService;
using OmidBank.IdentityAdmin.Infrastructure.InversionOfControl;

namespace OmidBank.IdentityAdmin.Endpoints.Host.IoC;

public static class BusinessIoCInitialization
{
    public static IServiceCollection InitializeBusinessDependency(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddInfrastructureServices(configuration);
        services.AddApplicationServices(configuration);
        return services;
    }
}
