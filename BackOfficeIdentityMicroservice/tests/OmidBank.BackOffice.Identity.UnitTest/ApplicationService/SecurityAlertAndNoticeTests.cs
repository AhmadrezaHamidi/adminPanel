using NSubstitute.ExceptionExtensions;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using OmidBank.BackOffice.Identity.Core.ApplicationService.Services.Notices;
using OmidBank.BackOffice.Identity.Core.ApplicationService.Services.SecurityAlerts;
using OmidBank.BackOffice.Identity.Core.Contracts.DAL.SecurityEvents;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.Authentication.Abstractions;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.Common.Abstractions;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.Notices;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.SecurityAlerts;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.SecurityEvents.Abstractions;
using OmidBank.BackOffice.Identity.Core.Domain.SecurityEvents;
using OmidBank.BackOffice.Identity.UnitTest.TestData;

namespace OmidBank.BackOffice.Identity.UnitTest.ApplicationService;

public class SecurityAlertAndNoticeTests
{
    private readonly ISmsSender _sms = Substitute.For<ISmsSender>();
    private readonly ISecurityEventsQueryRepository _events = Substitute.For<ISecurityEventsQueryRepository>();
    private readonly ISecurityEventLog _log = Substitute.For<ISecurityEventLog>();

    private SecurityAlertService Alerts(params string[] mobiles) => new(_events, _log, _sms,
        Options.Create(new SecurityAlertOptions
        {
            Mobiles = [.. mobiles],
            Rules = [new AlertRule { Name = "R", Types = [ESecurityEventType.LoginFailed], By = EAlertGroup.Ip, Threshold = 3 }]
        }),
        new FixedTimeProvider(Make.Now), NullLogger<SecurityAlertService>.Instance);

    [Fact]
    public async Task a_rule_over_its_threshold_writes_one_alert_event_and_texts_the_team()
    {
        _events.CountSinceAsync(default!, default, default, default).ReturnsForAnyArgs([("1.2.3.4", 3), ("5.6.7.8", 2)]);
        _sms.SendNoticeAsync(default!, default!, default).ReturnsForAnyArgs(true);

        var raised = await Alerts("09120000000").EvaluateAsync(CancellationToken.None);

        raised.Should().Be(1);
        await _log.Received(1).WriteNowAsync(ESecurityEventType.SecurityAlert, false, Arg.Any<Guid?>(), Arg.Any<string?>(),
            Arg.Is<string>(r => r.StartsWith("R:1.2.3.4")), Arg.Any<CancellationToken>());
        await _sms.Received(1).SendNoticeAsync("09120000000", Arg.Is<string>(m => m.Contains("R:1.2.3.4")), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task an_alert_already_raised_in_the_window_is_not_raised_again()
    {
        _events.CountSinceAsync(default!, default, default, default).ReturnsForAnyArgs([("1.2.3.4", 9)]);
        _events.AlertExistsAsync(default!, default, default).ReturnsForAnyArgs(true);

        (await Alerts("09120000000").EvaluateAsync(CancellationToken.None)).Should().Be(0);

        await _log.DidNotReceiveWithAnyArgs().WriteNowAsync(default, default, default, default, default, default);
        await _sms.DidNotReceiveWithAnyArgs().SendNoticeAsync(default!, default!, default);
    }

    [Fact]
    public async Task a_failing_alert_sms_does_not_stop_the_alert()
    {
        _events.CountSinceAsync(default!, default, default, default).ReturnsForAnyArgs([("1.2.3.4", 3)]);
        _sms.SendNoticeAsync(default!, default!, default).ThrowsForAnyArgs(new HttpRequestException());

        (await Alerts("09120000000").EvaluateAsync(CancellationToken.None)).Should().Be(1);
    }

    private UserNotifier Notifier(NoticeOptions? options = null)
    {
        var context = Substitute.For<IRequestContext>();
        context.IpAddress.Returns("9.9.9.9");
        return new UserNotifier(_sms, context, Options.Create(options ?? new NoticeOptions()),
            new FixedTimeProvider(Make.Now), NullLogger<UserNotifier>.Instance);
    }

    [Fact]
    public async Task login_notice_goes_to_the_users_mobile_with_time_and_ip()
    {
        var user = Make.User();
        _sms.SendNoticeAsync(default!, default!, default).ReturnsForAnyArgs(true);

        await Notifier().LoginAsync(user, CancellationToken.None);

        await _sms.Received(1).SendNoticeAsync(user.Mobile.Value,
            Arg.Is<string>(m => m.Contains("9.9.9.9") && m.Contains("2026-11-30 10:00")), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task a_disabled_notice_sends_nothing_and_a_failing_sms_does_not_throw()
    {
        await Notifier(new NoticeOptions { LoginEnabled = false }).LoginAsync(Make.User(), CancellationToken.None);
        await _sms.DidNotReceiveWithAnyArgs().SendNoticeAsync(default!, default!, default);

        _sms.SendNoticeAsync(default!, default!, default).ThrowsForAnyArgs(new HttpRequestException());
        var act = () => Notifier().PasswordChangedAsync(Make.User(), CancellationToken.None);
        await act.Should().NotThrowAsync();
    }
}
