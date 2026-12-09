using OmidBank.BackOffice.Identity.Core.Contracts.Services.Authentication.Abstractions;
using OmidBank.BackOffice.Identity.Core.ApplicationService.Services.Common;
using OmidBank.BackOffice.Identity.Core.Contracts.DAL.PanelUsers;
using OmidBank.BackOffice.Identity.Core.Contracts.DAL.Permissions;
using OmidBank.BackOffice.Identity.Core.Contracts.DAL.Roles;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.Common.Abstractions;
using OmidBank.BackOffice.Identity.Core.Domain.Common;
using OmidBank.BackOffice.Identity.Core.Domain.PanelUsers;
using OmidBank.BackOffice.Identity.Core.Domain.Roles;

namespace OmidBank.BackOffice.Identity.UnitTest.TestData;

internal static class Make
{
    public static readonly DateTime Now = new(2026, 11, 30, 10, 0, 0, DateTimeKind.Local);
    public static readonly FakePasswordHasher Hasher = new();

    public static ISmsSender Sms()
    {
        var sms = Substitute.For<ISmsSender>();
        sms.SendTemporaryPasswordAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<CancellationToken>()).Returns(true);
        return sms;
    }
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

    /// <summary>
    /// An active admin stored in <paramref name="users"/> and signed in; their keys come from
    /// <paramref name="permissionsQuery"/> (none by default), so by default they may manage users with no admin.* key.
    /// </summary>
    public static AccessAuthority SignedInAdmin(IPanelUsersCommandRepository users, IRolesCommandRepository roles,
        PanelUser? admin = null, IPermissionsQueryRepository? permissionsQuery = null)
    {
        admin ??= PanelUser.Register(UserName.Of("qa.signed.in"), NationalCode.Of("0013542419"), Msisdn.Of("09129876543"),
            new PanelUserDetails(null, null, null, null, null), PlainPassword.Of(TemporaryPassword), Hasher, Now);
        users.RetrieveAsync(admin.Id, Arg.Any<CancellationToken>()).Returns(admin);
        var context = Substitute.For<IRequestContext>();
        context.CurrentUserId.Returns(admin.Id);
        return new AccessAuthority(context, users, roles, permissionsQuery ?? Substitute.For<IPermissionsQueryRepository>());
    }
}
