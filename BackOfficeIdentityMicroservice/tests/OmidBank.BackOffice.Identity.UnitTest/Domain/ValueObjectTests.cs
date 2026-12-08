using OmidBank.BackOffice.Identity.Core.Domain.Common;
using OmidBank.BackOffice.Identity.Core.Domain.Common.Exceptions;
using OmidBank.BackOffice.Identity.Core.Domain.PanelUsers;
using OmidBank.BackOffice.Identity.Core.Domain.PanelUsers.Exceptions;

namespace OmidBank.BackOffice.Identity.UnitTest.Domain;

public class ValueObjectTests
{
    [Theory]
    [InlineData("admin")]
    [InlineData("Super_Admin")]
    [InlineData("ROOT")]
    public void reserved_user_names_are_refused(string name)
    {
        var act = () => UserName.Of(name);

        act.Should().Throw<UserNameReservedException>();
    }

    [Fact]
    public void an_old_reserved_name_still_loads_so_it_can_be_renamed()
    {
        UserName.Reconstitute("admin").Value.Should().Be("admin");
    }

    [Theory]
    [InlineData("0499370899", true)]
    [InlineData("0499370898", false)]
    [InlineData("1111111111", false)]
    [InlineData("12345", false)]
    public void national_code_check_digit(string code, bool valid)
    {
        NationalCode.IsValid(code).Should().Be(valid);
    }

    [Theory]
    [InlineData("+989121234567")]
    [InlineData("00989121234567")]
    [InlineData("0912-123-4567")]
    public void mobile_numbers_are_normalized(string input)
    {
        Msisdn.Of(input).Value.Should().Be("09121234567");
    }

    [Fact]
    public void a_landline_is_not_a_mobile()
    {
        var act = () => Msisdn.Of("02188888888");

        act.Should().Throw<MsisdnInvalidException>();
    }

    [Fact]
    public void the_masked_mobile_hides_the_middle()
    {
        Msisdn.Of("09121234567").Masked.Should().Be("0912***4567");
    }
}
