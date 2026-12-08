using System.Net;

namespace OmidBank.ResourceSample.Tests;

/// <summary>QA RES-14 and the Redis dependency: Redis down at start is survived, Redis missing on Production is refused.</summary>
public class RedisDependencyTests
{
    [Fact]
    public async Task Starts_and_serves_with_Redis_configured_but_down()
    {
        var user = Guid.NewGuid();
        var token = TestTokens.Issue(user);
        var fake = new FakeBackOfficeIdentity();
        fake.Allow(token, Access.Of(user));
        using var app = new SampleApp(fake, "127.0.0.1:1,connectTimeout=200", "down");

        var answer = await app.ClientWith(token).GetAsync("api/v1/me");

        Assert.Equal(HttpStatusCode.OK, answer.StatusCode);
    }

    [Fact]
    public void Refuses_to_start_on_Production_without_Redis()
    {
        using var app = new SampleApp(new FakeBackOfficeIdentity(), redis: null, environment: "Production");

        var error = Assert.ThrowsAny<Exception>(() => app.CreateClient());

        Assert.Contains("ConnectionStrings:Redis", error.ToString());
    }
}
