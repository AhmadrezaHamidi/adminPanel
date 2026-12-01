using System.Reflection;
using FluentValidation;
using MediatR;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using OmidBank.AdminPanel.Core.ApplicationService.Behaviors;
using OmidBank.AdminPanel.Core.ApplicationService.Services.DomainEvents;
using OmidBank.AdminPanel.Core.ApplicationService.Services.PanelSessions;
using OmidBank.AdminPanel.Core.Contracts.DAL.DomainEvents;
using OmidBank.AdminPanel.Core.ApplicationService.Services.SecurityEvents;
using OmidBank.AdminPanel.Core.Contracts.Services.Approvals.Abstractions;
using OmidBank.AdminPanel.Core.Contracts.Services.Approvals.Options;
using OmidBank.AdminPanel.Core.Contracts.Services.Authentication.Options;
using OmidBank.AdminPanel.Core.Contracts.Services.PanelUsers.Options;
using OmidBank.AdminPanel.Core.Contracts.Services.SecurityEvents.Abstractions;
using OmidBank.AdminPanel.Core.DomainService.PanelSessions;
using OmidBank.AdminPanel.Core.DomainService.Permissions;
using OmidBank.AdminPanel.Core.DomainService.Policies;
using Microsoft.Extensions.Options;

namespace OmidBank.AdminPanel.Core.ApplicationService;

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
        services.Configure<ApprovalOptions>(config.GetSection(ApprovalOptions.SectionName));
        services.Configure<SodOptions>(config.GetSection(SodOptions.SectionName));
        services.AddSingleton(sp => new SegregationOfDutiesPolicy<Guid>(
            sp.GetRequiredService<IOptions<SodOptions>>().Value.Conflicts.Select(c => (c.First, c.Second))));
        services.AddSingleton(TimeProvider.System);
        services.AddSingleton<IPanelSessionPolicy, PanelSessionPolicy>();
        services.AddSingleton<IPermissionHierarchyPolicy, PermissionHierarchyPolicy>();
        services.AddScoped<ISecurityEventLog, SecurityEventLog>();
        services.AddScoped<IPanelSessionRevoker, PanelSessionRevoker>();
        services.AddScoped<IDomainEventDispatcher, MediatRDomainEventDispatcher>();

        services.Scan(scan => scan
            .FromAssemblies(currentAssembly)
            .AddClasses(classes => classes.Where(t => t.Name.EndsWith("Service")))
            .AsMatchingInterface()
            .WithScopedLifetime()
            .AddClasses(classes => classes.AssignableTo<IApprovalHandler>())
            .As<IApprovalHandler>()
            .WithScopedLifetime());

        return services;
    }
}
