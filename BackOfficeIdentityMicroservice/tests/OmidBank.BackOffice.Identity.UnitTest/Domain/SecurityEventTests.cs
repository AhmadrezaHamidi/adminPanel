using OmidBank.BackOffice.Identity.Core.Domain.SecurityEvents;
using OmidBank.BackOffice.Identity.UnitTest.TestData;

namespace OmidBank.BackOffice.Identity.UnitTest.Domain;

public class SecurityEventTests
{
    [Fact]
    public void tokens_never_reach_the_log()
    {
        const string jwt = "eyJhbGciOiJIUzI1NiJ9.eyJzdWIiOiIxIn0.c2lnbmF0dXJl";

        var entry = SecurityEvent.Record(ESecurityEventType.AccessDenied, false, null, "m.karimi",
            $"header Bearer {jwt}", new SecurityEventContext("10.0.0.1", jwt, "/api/v1/roles", null), Make.Now);

        entry.Reason.Should().NotContain(jwt).And.Contain("[token]");
        entry.UserAgent.Should().Be("[token]");
    }

    [Fact]
    public void long_fields_are_cut()
    {
        var entry = SecurityEvent.Record(ESecurityEventType.LoginFailed, false, null, new string('u', 80),
            new string('r', 900), SecurityEventContext.None, Make.Now);

        entry.UserName.Should().HaveLength(SecurityEvent.UserNameMaxLength);
        entry.Reason.Should().HaveLength(SecurityEvent.ReasonMaxLength);
    }
}
