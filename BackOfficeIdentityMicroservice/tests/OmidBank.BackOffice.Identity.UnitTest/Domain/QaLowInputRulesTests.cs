using OmidBank.BackOffice.Identity.Core.Domain.Branches;
using OmidBank.BackOffice.Identity.Core.Domain.Common;
using OmidBank.BackOffice.Identity.Core.Domain.Common.Exceptions;
using OmidBank.BackOffice.Identity.Core.Domain.PanelUsers;
using OmidBank.BackOffice.Identity.Core.Domain.PanelUsers.Exceptions;
using OmidBank.BackOffice.Identity.UnitTest.TestData;

namespace OmidBank.BackOffice.Identity.UnitTest.Domain;

/// <summary>QA AUT-17 (password contains the user name) and BRN-04/USR-14 (markup in names and codes).</summary>
public class QaLowInputRulesTests
{
    [Theory]
    [InlineData("m.karimi123")]
    [InlineData("Xx-M.KARIMI-9")]
    public void a_new_user_cannot_get_a_password_that_contains_the_user_name(string password)
    {
        var register = () => PanelUser.Register(UserName.Of("m.karimi"), NationalCode.Of("0499370899"),
            Msisdn.Of("09121234567"), new PanelUserDetails("مهسا کریمی", null, null, null, null),
            PlainPassword.Of(password), Make.Hasher, Make.Now);

        register.Should().Throw<PasswordContainsUserNameException>();
    }

    [Fact]
    public void a_reset_password_cannot_contain_the_user_name()
    {
        var user = Make.User();

        var reset = () => user.ResetPassword(PlainPassword.Of("m.karimi99"), Make.Hasher, Make.Now);

        reset.Should().Throw<PasswordContainsUserNameException>();
    }

    [Fact]
    public void a_changed_password_cannot_contain_the_user_name()
    {
        var user = Make.User();

        var change = () => user.ChangePassword(Make.TemporaryPassword, PlainPassword.Of("New-m.Karimi-1"), Make.Hasher, Make.Now);

        change.Should().Throw<PasswordContainsUserNameException>();
    }

    [Fact]
    public void a_password_without_the_user_name_is_accepted()
    {
        var user = Make.User();

        user.ChangePassword(Make.TemporaryPassword, PlainPassword.Of("Another12345"), Make.Hasher, Make.Now);

        user.MustChangePassword.Should().BeFalse();
    }

    [Theory]
    [InlineData("<script>alert(1)</script>")]
    [InlineData("a>b")]
    [InlineData("<b>")]
    public void markup_is_refused(string text) =>
        FluentActions.Invoking(() => PlainText.Ensure(text)).Should().Throw<TextMarkupNotAllowedException>();

    [Theory]
    [InlineData(null)]
    [InlineData("شعبه مرکزی - ۱۰۱ (تهران) & co.")]
    public void plain_text_is_kept(string? text) => PlainText.Ensure(text).Should().Be(text);

    [Fact]
    public void a_branch_code_or_title_with_markup_is_refused()
    {
        FluentActions.Invoking(() => Branch.Register("<b>1</b>", "شعبه", Make.Now)).Should().Throw<TextMarkupNotAllowedException>();
        FluentActions.Invoking(() => Branch.Register("101", "<img src=x>", Make.Now)).Should().Throw<TextMarkupNotAllowedException>();
    }

    [Fact]
    public void a_full_name_with_markup_is_refused()
    {
        var user = Make.User();

        var change = () => user.ChangeProfile(new PanelUserDetails("<script>x</script>", null, null, null, null), [], Make.Now);

        change.Should().Throw<TextMarkupNotAllowedException>();
    }
}
