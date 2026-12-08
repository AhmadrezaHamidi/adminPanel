using OmidBank.BackOffice.Identity.Core.ApplicationService;
using OmidBank.BackOffice.Identity.Infrastructure.InversionOfControl;

namespace OmidBank.BackOffice.Identity.Endpoints.Host.IoC;

public static class BusinessIoCInitialization
{
    public static IServiceCollection InitializeBusinessDependency(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddInfrastructureServices(configuration);
        services.AddApplicationServices(configuration);
        return services;
    }
}
