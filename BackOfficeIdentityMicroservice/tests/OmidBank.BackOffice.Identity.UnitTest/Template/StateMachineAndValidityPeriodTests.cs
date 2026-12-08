using OmidBank.BackOffice.Identity.Core.Domain.Common;
using OmidBank.BackOffice.Identity.Core.Domain.Common.Exceptions;
using OmidBank.BackOffice.Identity.UnitTest.TestData;

namespace OmidBank.BackOffice.Identity.UnitTest.Template;

/// <summary>Template building blocks: StateMachine and ValidityPeriod.</summary>
public class StateMachineAndValidityPeriodTests
{
    public enum EDoor { Closed = 1, Open = 2, Locked = 3 }

    private static readonly StateMachine<EDoor> Door = new StateMachine<EDoor>()
        .Allow(EDoor.Closed, EDoor.Open, EDoor.Locked)
        .Allow(EDoor.Open, EDoor.Closed)
        .Allow(EDoor.Locked, EDoor.Closed);

    [Theory]
    [InlineData(EDoor.Closed, EDoor.Open, true)]
    [InlineData(EDoor.Closed, EDoor.Locked, true)]
    [InlineData(EDoor.Open, EDoor.Locked, false)]
    [InlineData(EDoor.Locked, EDoor.Open, false)]
    [InlineData(EDoor.Open, EDoor.Open, false)]
    public void only_declared_moves_are_allowed(EDoor from, EDoor to, bool allowed) =>
        Door.CanMove(from, to).Should().Be(allowed);

    [Fact]
    public void a_refused_move_names_both_states()
    {
        var act = () => Door.EnsureCanMove(EDoor.Open, EDoor.Locked);

        act.Should().Throw<StateTransitionInvalidException>().Which.Message.Should().Contain("Open").And.Contain("Locked");
    }

    [Fact]
    public void allow_can_be_called_twice_for_one_state()
    {
        var machine = new StateMachine<EDoor>().Allow(EDoor.Open, EDoor.Closed).Allow(EDoor.Open, EDoor.Locked);

        machine.CanMove(EDoor.Open, EDoor.Closed).Should().BeTrue();
        machine.CanMove(EDoor.Open, EDoor.Locked).Should().BeTrue();
    }

    [Fact]
    public void a_period_includes_its_start_and_excludes_its_end()
    {
        var period = ValidityPeriod.For(Make.Now, TimeSpan.FromDays(14));

        period.IsActiveAt(Make.Now.AddTicks(-1)).Should().BeFalse();
        period.IsActiveAt(Make.Now).Should().BeTrue();
        period.IsActiveAt(Make.Now.AddDays(14).AddTicks(-1)).Should().BeTrue();
        period.IsActiveAt(Make.Now.AddDays(14)).Should().BeFalse();
        period.HasEndedAt(Make.Now.AddDays(14)).Should().BeTrue();
    }

    [Fact]
    public void a_period_without_end_never_ends()
    {
        var period = ValidityPeriod.Forever(Make.Now);

        period.IsActiveAt(Make.Now.AddYears(50)).Should().BeTrue();
        period.HasEndedAt(Make.Now.AddYears(50)).Should().BeFalse();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void the_end_must_be_after_the_start(int minutes)
    {
        var act = () => ValidityPeriod.Of(Make.Now, Make.Now.AddMinutes(minutes));

        act.Should().Throw<ValidityPeriodInvalidException>();
    }
}
