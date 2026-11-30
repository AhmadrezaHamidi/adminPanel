using FluentAssertions;
using OmidBank.Common.Domain;
using OmidBank.Common.Exceptions;

namespace OmidBank.Common.UnitTest;

public sealed class DomainAndExceptionTests
{
    private sealed class TestAggregate : AggregateRoot<int>
    {
        public void Created(DateTime now) => StampCreated(now);
        public void Touched(DateTime now) => Touch(now);
        public void Restored(DateTime created, DateTime modified) => RestoreTimestamps(created, modified);
    }

    [Fact]
    public void AggregateRoot_stamps_and_touches_timestamps()
    {
        var aggregate = new TestAggregate();
        aggregate.BusinessId.Should().NotBe(Guid.Empty);

        var now = DateTime.UtcNow;
        aggregate.Created(now);
        aggregate.Touched(now.AddMinutes(1));

        var actDefault = () => aggregate.Created(default);
        actDefault.Should().Throw<ArgumentException>();
    }

    [Fact]
    public void BusinessIds_helpers_validate_input()
    {
        BusinessIds.New().Should().NotBe(Guid.Empty);
        BusinessIds.Require(Guid.NewGuid()).Should().NotBe(Guid.Empty);
        var act = () => BusinessIds.Require(Guid.Empty);
        act.Should().Throw<ArgumentException>();
        BusinessIds.Optional((Guid?)null).Should().BeNull();
        var actEmpty = () => BusinessIds.Optional(Guid.Empty);
        actEmpty.Should().Throw<ArgumentException>();
    }

    [Fact]
    public void Exceptions_carry_messages()
    {
        new DomainRuleViolationException("d").Message.Should().Be("d");
        new NonRecoverableException("n", new InvalidOperationException()).InnerException.Should().NotBeNull();
        new RecoverableException("r").Message.Should().Be("r");
    }
}
