using System.Reflection;
using FluentValidation;
using MediatR;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using OmidBank.IdentityAdmin.Core.ApplicationService.Behaviors;
using OmidBank.IdentityAdmin.Core.ApplicationService.Services.SecurityEvents;
using OmidBank.IdentityAdmin.Core.Contracts.Services.Authentication.Options;
using OmidBank.IdentityAdmin.Core.Contracts.Services.PanelUsers.Options;
using OmidBank.IdentityAdmin.Core.Contracts.Services.SecurityEvents.Abstractions;
using OmidBank.IdentityAdmin.Core.DomainService.PanelSessions;

namespace OmidBank.IdentityAdmin.Core.ApplicationService;

public static class DependencyInjectionExtension
{
    public static IServiceCollection AddApplicationServices(this IServiceCollection services, IConfiguration config)
    {
        var currentAssembly = Assembly.GetExecutingAssembly();
        services.AddMediatR(cfg => cfg.RegisterServicesFromAssembly(currentAssembly));
        services.AddValidatorsFromAssembly(currentAssembly);
        services.AddTransient(typeof(IPipelineBehavior<,>), typeof(ValidationBehavior<,>));
        services.Configure<LoginOptions>(config.GetSection(LoginOptions.SectionName));
        services.Configure<PanelUserOptions>(config.GetSection(PanelUserOptions.SectionName));
        services.AddSingleton(TimeProvider.System);
        services.AddSingleton<IPanelSessionPolicy, PanelSessionPolicy>();
        services.AddScoped<ISecurityEventLog, SecurityEventLog>();

        services.Scan(scan => scan
            .FromAssemblies(currentAssembly)
            .AddClasses(classes => classes.Where(t => t.Name.EndsWith("Service")))
            .AsMatchingInterface()
            .WithScopedLifetime());

        return services;
    }
}
