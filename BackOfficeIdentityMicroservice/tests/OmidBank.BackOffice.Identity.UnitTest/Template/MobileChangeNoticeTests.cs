using Microsoft.Extensions.Options;
using NSubstitute.ExceptionExtensions;
using OmidBank.BackOffice.Identity.Core.ApplicationService.Services.DomainEvents;
using OmidBank.BackOffice.Identity.Core.Contracts.DAL.PanelUsers;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.Authentication.Abstractions;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.PanelUsers.Options;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.SecurityEvents.Abstractions;
using OmidBank.BackOffice.Identity.Core.Domain.Common;
using OmidBank.BackOffice.Identity.Core.Domain.PanelUsers;
using OmidBank.BackOffice.Identity.Core.Domain.PanelUsers.Events;
using OmidBank.BackOffice.Identity.Core.Domain.SecurityEvents;
using OmidBank.BackOffice.Identity.UnitTest.TestData;
using OmidBank.Common.Domain;

namespace OmidBank.BackOffice.Identity.UnitTest.Template;

/// <summary>A new mobile number raises <see cref="MobileChanged"/>; its handler sends a notice SMS to the old number.</summary>
public class MobileChangeNoticeTests
{
    private readonly IPanelUsersCommandRepository _users = Substitute.For<IPanelUsersCommandRepository>();
    private readonly ISmsSender _sms = Substitute.For<ISmsSender>();
    private readonly ISecurityEventLog _securityLog = Substitute.For<ISecurityEventLog>();
    private readonly PanelUser _user = Make.User(); // mobile 09121234567

    private NotifyOldMobileOnChange Handler() =>
        new(_users, _sms, _securityLog, Options.Create(new PanelUserOptions()));

    private Task Notify(string oldMobile)
    {
        _user.ChangeIdentity(_user.NationalCode, Msisdn.Of("09129998888"), Make.Now);
        _users.RetrieveAsync(_user.Id, Arg.Any<CancellationToken>()).Returns(_user);
        return Handler().Handle(new DomainEventNotification<MobileChanged>(new MobileChanged(_user.Id, Make.Now, oldMobile)),
            CancellationToken.None);
    }

    [Fact]
    public void a_new_mobile_raises_one_event_with_the_old_number()
    {
        _user.ChangeIdentity(_user.NationalCode, Msisdn.Of("09129998888"), Make.Now);

        var changed = _user.DomainEvents.Should().ContainSingle().Which.Should().BeOfType<MobileChanged>().Subject;
        changed.PanelUserId.Should().Be(_user.Id);
        changed.OldMobile.Should().Be("09121234567");
    }

    [Fact]
    public void changing_only_the_national_code_or_nothing_raises_no_event()
    {
        _user.ChangeIdentity(NationalCode.Of("0013542419"), _user.Mobile, Make.Now);
        _user.ChangeIdentity(_user.NationalCode, Msisdn.Of("0912 123 4567"), Make.Now);

        _user.DomainEvents.Should().BeEmpty();
    }

    [Fact]
    public async Task the_old_number_gets_a_notice_with_only_the_last_4_digits_of_the_new_one()
    {
        _sms.SendNoticeAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<CancellationToken>()).Returns(true);

        await Notify("09121234567");

        await _sms.Received(1).SendNoticeAsync("09121234567",
            Arg.Is<string>(m => m.Contains("***8888") && !m.Contains("09129998888") && !m.Contains(_user.UserName.Value)),
            Arg.Any<CancellationToken>());
        await _securityLog.DidNotReceiveWithAnyArgs().WriteNowAsync(default, default, default, default, default, default);
    }

    [Fact]
    public async Task a_refused_sms_is_recorded_and_does_not_throw()
    {
        _sms.SendNoticeAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<CancellationToken>()).Returns(false);

        await Notify("09121234567");

        await _securityLog.Received(1).WriteNowAsync(ESecurityEventType.MobileChanged, false, _user.Id,
            _user.UserName.Value, "notice sms failed", Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task a_throwing_sms_sender_is_recorded_and_does_not_throw()
    {
        _sms.SendNoticeAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<CancellationToken>())
            .ThrowsAsync(new HttpRequestException("down"));

        await Notify("09121234567");

        await _securityLog.Received(1).WriteNowAsync(ESecurityEventType.MobileChanged, false, _user.Id,
            _user.UserName.Value, "notice sms failed", Arg.Any<CancellationToken>());
    }

    [Theory]
    [InlineData("09121234567", "***4567")]
    [InlineData("123", "***")]
    [InlineData(null, "***")]
    public void the_mask_keeps_only_the_last_4_digits(string? mobile, string expected) =>
        MobileMask.Of(mobile).Should().Be(expected);
}
