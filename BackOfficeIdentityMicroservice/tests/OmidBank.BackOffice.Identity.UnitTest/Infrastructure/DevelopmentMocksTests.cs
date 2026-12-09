using FluentAssertions;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.Authentication.Abstractions;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.PanelUsers.Abstractions;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.PanelUsers.Enums;
using OmidBank.BackOffice.Identity.Infrastructure.Services;
using OmidBank.BackOffice.Identity.Infrastructure.Services.Development;
using OmidBank.BackOffice.Identity.Infrastructure.Services.Otp;
using OmidBank.BackOffice.Identity.Infrastructure.Services.Shahkar;
using OmidBank.BackOffice.Identity.Infrastructure.Services.Sms;
using Xunit;

namespace OmidBank.BackOffice.Identity.UnitTest.Infrastructure;

public class DevelopmentMocksTests
{
    private static ServiceProvider Build(bool mocks)
    {
        var services = new ServiceCollection().AddLogging();
        services.AddThirdPartyServices(new ConfigurationBuilder().Build());
        if (mocks)
            services.AddDevelopmentMocks();
        return services.BuildServiceProvider();
    }

    [Fact]
    public void Without_mocks_the_real_clients_are_registered()
    {
        using var provider = Build(mocks: false);
        using var scope = provider.CreateScope();

        scope.ServiceProvider.GetRequiredService<ISmsSender>().Should().BeOfType<SmsSender>();
        scope.ServiceProvider.GetRequiredService<IIdentityVerifier>().Should().BeOfType<ShahkarIdentityVerifier>();
        scope.ServiceProvider.GetRequiredService<IOtpCodeGenerator>().Should().BeOfType<OtpCodeGenerator>();
    }

    [Fact]
    public async Task Mocks_replace_sms_shahkar_and_the_code()
    {
        using var provider = Build(mocks: true);
        using var scope = provider.CreateScope();

        (await scope.ServiceProvider.GetRequiredService<ISmsSender>().SendLoginCodeAsync("09120000000", "123456", default))
            .Should().BeTrue();
        (await scope.ServiceProvider.GetRequiredService<ISmsSender>().SendNoticeAsync("09120000000", "notice", default))
            .Should().BeTrue();
        (await scope.ServiceProvider.GetRequiredService<IIdentityVerifier>().MatchAsync("09120000000", "0499370899", default))
            .Should().Be(EIdentityMatch.Matched);
        scope.ServiceProvider.GetRequiredService<IOtpCodeGenerator>().Next().Value.Should().Be(DevelopmentMocks.OtpCode);
    }

    [Fact]
    public void Real_generator_gives_random_six_digit_codes()
    {
        var generator = new OtpCodeGenerator();
        var codes = Enumerable.Range(0, 50).Select(_ => generator.Next().Value).ToList();

        codes.Should().AllSatisfy(code => code.Should().MatchRegex("^[0-9]{6}$"));
        codes.Distinct().Count().Should().BeGreaterThan(1);
    }
}
