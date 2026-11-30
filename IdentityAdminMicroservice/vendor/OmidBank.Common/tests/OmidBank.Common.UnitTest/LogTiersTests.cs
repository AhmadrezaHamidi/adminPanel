using FluentAssertions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using OmidBank.Common.Observability.Contracts;

namespace OmidBank.Common.UnitTest;

public sealed class LogTiersTests
{
    [Fact]
    public void WithTier_creates_scopes_for_all_tiers()
    {
        ILogger logger = NullLogger.Instance;
        using (logger.Gold(("k", "v"))) { }
        using (logger.Silver(("k", "v"))) { }
        using (logger.Bronze(("k", "v"))) { }
        using (logger.WithTier(ELogTiers.Gold)) { }
        using (logger.WithTier(ELogTiers.Silver, ("a", 1))) { }
        using (logger.WithTier(ELogTiers.Bronze)) { }
        var act = () => logger.WithTier((ELogTiers)999);
        act.Should().Throw<ArgumentOutOfRangeException>();
    }
}
