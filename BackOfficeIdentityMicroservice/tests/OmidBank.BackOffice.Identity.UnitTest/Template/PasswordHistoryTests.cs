using OmidBank.BackOffice.Identity.Core.Domain.PanelUsers;
using OmidBank.BackOffice.Identity.Core.Domain.PanelUsers.Exceptions;
using OmidBank.BackOffice.Identity.Infrastructure.EfSqlServer.Entities.PanelUsers.MappingProfile;
using OmidBank.BackOffice.Identity.UnitTest.TestData;

namespace OmidBank.BackOffice.Identity.UnitTest.Template;

/// <summary>Template: none of the last 5 passwords (the current one included) can be chosen again.</summary>
public class PasswordHistoryTests
{
    private static PanelUser UserWithPasswords(params string[] passwords)
    {
        var user = Make.User();
        user.ReplaceTemporaryPassword(PlainPassword.Of(passwords[0]), Make.Hasher, Make.Now);
        var current = passwords[0];
        foreach (var next in passwords.Skip(1))
        {
            user.ChangePassword(current, PlainPassword.Of(next), Make.Hasher, Make.Now);
            current = next;
        }

        return user;
    }

    [Theory]
    [InlineData("Pass00001")]
    [InlineData("Pass00002")]
    [InlineData("Pass00005")]
    public void one_of_the_last_five_passwords_is_refused(string reused)
    {
        var user = UserWithPasswords("Pass00001", "Pass00002", "Pass00003", "Pass00004", "Pass00005");

        var act = () => user.ChangePassword("Pass00005", PlainPassword.Of(reused), Make.Hasher, Make.Now);

        act.Should().Throw<PasswordReusedException>();
    }

    [Fact]
    public void the_sixth_password_back_may_be_used_again()
    {
        var user = UserWithPasswords("Pass00001", "Pass00002", "Pass00003", "Pass00004", "Pass00005", "Pass00006");

        user.ChangePassword("Pass00006", PlainPassword.Of("Pass00001"), Make.Hasher, Make.Now);

        user.PasswordHistory.Should().HaveCount(PanelUser.PasswordHistorySize - 1);
    }

    [Fact]
    public void an_admin_reset_keeps_the_old_password_in_the_history()
    {
        var user = UserWithPasswords("Pass00001");

        user.ResetPassword(PlainPassword.Of("Temp99999"), Make.Hasher, Make.Now);

        user.PasswordHistory[0].Should().Be(Make.Hasher.Hash(PlainPassword.Of("Pass00001")));
    }

    [Fact]
    public void the_history_survives_the_ef_mapping_in_order_and_an_update_in_place()
    {
        var user = UserWithPasswords("Pass00001", "Pass00002", "Pass00003");
        var entity = PanelUserEntityProfile.ToEntity(user);

        PanelUserEntityProfile.ToDomain(entity).PasswordHistory.Should().Equal(user.PasswordHistory);

        user.ChangePassword("Pass00003", PlainPassword.Of("Pass00004"), Make.Hasher, Make.Now);
        PanelUserEntityProfile.Apply(entity, user);

        entity.PasswordHistory.OrderBy(row => row.Position).Select(row => row.PasswordHash)
            .Should().Equal(user.PasswordHistory.Select(hash => hash.Value));
    }
}
