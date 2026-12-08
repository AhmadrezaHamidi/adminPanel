using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.Authentication.Abstractions;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.PanelUsers.Abstractions;

namespace OmidBank.BackOffice.Identity.Infrastructure.Services.Development;

/// <summary>
/// Development only (the Host calls <see cref="AddDevelopmentMocks"/> when the environment is Development and
/// <c>Development:UseMocks</c> is not false): no call leaves the machine. The login code is always <see cref="OtpCode"/>,
/// no SMS is sent, and Shahkar always answers "matched". Staging and Production never register these:
/// <see cref="ExternalServicesGuard"/> refuses to start them without the real settings.
/// </summary>
public static class DevelopmentMocks
{
    /// <summary>The fixed login code in Development.</summary>
    public const string OtpCode = "123456";

    /// <summary>Replaces the SMS sender, the OTP generator and the Shahkar client. Call after the real registrations.</summary>
    public static IServiceCollection AddDevelopmentMocks(this IServiceCollection services)
    {
        services.Replace(ServiceDescriptor.Singleton<IOtpCodeGenerator, FixedOtpCodeGenerator>());
        services.Replace(ServiceDescriptor.Scoped<ISmsSender, MockSmsSender>());
        services.Replace(ServiceDescriptor.Scoped<IIdentityVerifier, MockIdentityVerifier>());
        return services;
    }
}
