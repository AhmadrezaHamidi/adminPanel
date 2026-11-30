using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using OmidBank.Common.Controllers.Attributes;
using OmidBank.Common.Cryptography;
using OmidBank.Common.Cryptography.Abstraction;
using OmidBank.Common.Helper.Http;
using OmidBank.Common.Observability.Grpc;
using OmidBank.Common.Observability.HttpClientHandler;

namespace OmidBank.Common;

public static class DependencyInjection
{
    public static IServiceCollection Initialize(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddHttpHelper(configuration);

        if (services.All(descriptor => descriptor.ServiceType != typeof(IDistributedCache)))
            services.AddDistributedMemoryCache();

        services.AddSingleton<IEncryption, Encryption>();
        services.AddSingleton<GrpcLoggingInterceptor>();
        services.AddSingleton<GrpcCryptographyInterceptor>();
        services.AddTransient<ExternalHttpLoggingHandler>();

        services.AddGrpc(options =>
        {
            options.Interceptors.Add<GrpcCryptographyInterceptor>();
            options.Interceptors.Add<GrpcLoggingInterceptor>();
        });

        services.Scan(scan => scan
            .FromAssemblyOf<IHttpHelper>()
            .AddClasses(classes => classes.Where(type =>
                    type != typeof(HttpHelper)
                    && type != typeof(Encryption)
                    && ImplementsAssemblyInterface(type)))
            .AsImplementedInterfaces()
            .WithScopedLifetime());

        services.Scan(scan => scan
            .FromAssemblyOf<UnAuthorizeResponseHelper>()
            .AddClasses(classes => classes
                .InExactNamespaceOf<UnAuthorizeResponseHelper>()
                .Where(type => !typeof(Attribute).IsAssignableFrom(type)
                               || HasConstructorDependencies(type)))
            .AsSelf()
            .WithScopedLifetime());

        return services;
    }

    private static bool ImplementsAssemblyInterface(Type type) =>
        type.GetInterfaces().Any(i => i.Assembly == type.Assembly);

    private static bool HasConstructorDependencies(Type type) =>
        type.GetConstructors().Any(constructor => constructor.GetParameters().Length > 0);
}
