using OmidBank.AdminPanel.Core.ApplicationService;
using OmidBank.AdminPanel.Infrastructure.InversionOfControl;

namespace OmidBank.AdminPanel.Endpoints.Host.IoC;

public static class BusinessIoCInitialization
{
    public static IServiceCollection InitializeBusinessDependency(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddInfrastructureServices(configuration);
        services.AddApplicationServices(configuration);
        return services;
    }
}
