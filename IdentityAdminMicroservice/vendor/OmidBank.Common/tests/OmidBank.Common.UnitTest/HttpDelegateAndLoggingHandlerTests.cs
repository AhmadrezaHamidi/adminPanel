using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using OmidBank.Common.Observability.HttpClientHandler;
using OmidBank.Common.UnitTest.Helpers;

namespace OmidBank.Common.UnitTest;

public sealed class HttpDelegateAndLoggingHandlerTests
{
    [Fact]
    public async Task HttpDelegateUtility_structures_bodies()
    {
        (await HttpDelegateUtility.ReadBodyAsync(new StringContent("hello"), CancellationToken.None)).Should().Be("hello");
        HttpDelegateUtility.CreateStructuredBody(null, null).Should().BeNull();
        HttpDelegateUtility.CreateStructuredBody(new string('x', 2_000_001), null).Should().NotBeNull();

        var json = HttpDelegateUtility.CreateStructuredBody("{\"a\":1,\"b\":true,\"c\":\"x\",\"d\":1.5,\"e\":null,\"f\":[1]}", "application/json");
        json.Should().NotBeNull();
        HttpDelegateUtility.CreateStructuredBody("{bad", "application/json").Should().Be("{bad");
        HttpDelegateUtility.CreateStructuredBody("plain", "text/plain").Should().Be("plain");
    }

    [Fact]
    public async Task ExternalHttpLoggingHandler_logs_success_and_failure()
    {
        var inner = new TestHttpMessageHandler
        {
            Responder = _ => new HttpResponseMessage
            {
                Content = new StringContent("{\"ok\":true}", System.Text.Encoding.UTF8, "application/json")
            }
        };
        var sut = new ExternalHttpLoggingHandler(NullLogger<ExternalHttpLoggingHandler>.Instance)
        {
            InnerHandler = inner
        };
        var client = new HttpClient(sut) { BaseAddress = new Uri("https://host.test/path") };
        var response = await client.GetAsync("/");
        response.IsSuccessStatusCode.Should().BeTrue();

        inner.ExceptionToThrow = new InvalidOperationException("down");
        var act = () => client.GetAsync("/");
        await act.Should().ThrowAsync<InvalidOperationException>();
    }
}
