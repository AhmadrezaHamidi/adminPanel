using OmidBank.BackOffice.Identity.Core.ApplicationService.Services.Notices;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.Notices;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.SecurityAlerts;
using System.Reflection;
using FluentValidation;
using MediatR;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using OmidBank.BackOffice.Identity.Core.ApplicationService.Behaviors;
using OmidBank.BackOffice.Identity.Core.ApplicationService.Services.Common;
using OmidBank.BackOffice.Identity.Core.ApplicationService.Services.DomainEvents;
using OmidBank.BackOffice.Identity.Core.ApplicationService.Services.PanelSessions;
using OmidBank.BackOffice.Identity.Core.ApplicationService.Services.SecurityEvents;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.Authentication.Options;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.PanelUsers.Options;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.SecurityEvents.Abstractions;
using OmidBank.BackOffice.Identity.Core.DomainService.PanelSessions;
using OmidBank.BackOffice.Identity.Core.DomainService.Permissions;
using OmidBank.BackOffice.Identity.Core.DomainService.Policies;
using Microsoft.Extensions.Options;
using OmidBank.Common.Domain;

namespace OmidBank.BackOffice.Identity.Core.ApplicationService;

public static class DependencyInjectionExtension
{
    public static IServiceCollection AddApplicationServices(this IServiceCollection services, IConfiguration config)
    {
        var currentAssembly = Assembly.GetExecutingAssembly();
        services.AddMediatR(cfg => cfg.RegisterServicesFromAssembly(currentAssembly));
        services.AddValidatorsFromAssembly(currentAssembly);
        services.AddTransient(typeof(IPipelineBehavior<,>), typeof(ValidationBehavior<,>));
        services.Configure<LoginOptions>(config.GetSection(LoginOptions.SectionName));
        services.Configure<PasswordOptions>(config.GetSection(PasswordOptions.SectionName));
        services.Configure<PanelUserOptions>(config.GetSection(PanelUserOptions.SectionName));
        services.Configure<SodOptions>(config.GetSection(SodOptions.SectionName));
        services.AddSingleton(sp => new SegregationOfDutiesPolicy<Guid>(
            sp.GetRequiredService<IOptions<SodOptions>>().Value.Conflicts.Select(c => (c.First, c.Second))));
        services.AddSingleton(TimeProvider.System);
        services.AddSingleton<IPanelSessionPolicy, PanelSessionPolicy>();
        services.AddSingleton<IPermissionHierarchyPolicy, PermissionHierarchyPolicy>();
        services.Configure<NoticeOptions>(config.GetSection(NoticeOptions.SectionName));
        services.Configure<SecurityAlertOptions>(config.GetSection(SecurityAlertOptions.SectionName));
        services.AddScoped<IUserNotifier, UserNotifier>();
        services.AddScoped<ISecurityEventLog, SecurityEventLog>();
        services.AddScoped<IPanelSessionRevoker, PanelSessionRevoker>();
        services.AddScoped<AccessAuthority>();
        services.AddScoped<IDomainEventDispatcher, MediatRDomainEventDispatcher>();

        services.Scan(scan => scan
            .FromAssemblies(currentAssembly)
            .AddClasses(classes => classes.Where(t => t.Name.EndsWith("Service")))
            .AsMatchingInterface()
            .WithScopedLifetime());

        return services;
    }
}
