using OmidBank.BackOffice.Identity.Core.Domain.Common;
using OmidBank.BackOffice.Identity.Core.Domain.PanelUsers;
using OmidBank.BackOffice.Identity.Core.Domain.Roles;

namespace OmidBank.BackOffice.Identity.UnitTest.TestData;

internal static class Make
{
    public static readonly DateTime Now = new(2026, 11, 30, 10, 0, 0, DateTimeKind.Local);
    public static readonly FakePasswordHasher Hasher = new();
    public static readonly DeviceFingerprint Browser = DeviceFingerprint.FromUserAgent("Mozilla/5.0 Chrome/131");
    public static readonly DeviceFingerprint OtherBrowser = DeviceFingerprint.FromUserAgent("Mozilla/5.0 Firefox/133");

    public const string TemporaryPassword = "Temp12345";

    public static PanelUser User(string? branchCode = null) => PanelUser.Register(
        UserName.Of("m.karimi"),
        NationalCode.Of("0499370899"),
        Msisdn.Of("09121234567"),
        new PanelUserDetails("مهسا کریمی", null, null, branchCode, branchCode is null ? null : "شعبه مرکزی"),
        PlainPassword.Of(TemporaryPassword),
        Hasher,
        Now);

    public static Role RoleOf(ERoleScope scope, ERoleKind kind = ERoleKind.Role, bool active = true) =>
        Role.Register(kind, $"نقش {scope} {Guid.NewGuid():N}"[..20], null, null, scope, active, null, Now);
}
