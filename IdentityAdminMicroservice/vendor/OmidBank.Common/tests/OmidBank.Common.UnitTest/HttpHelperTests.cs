using FluentAssertions;
using Newtonsoft.Json;
using OmidBank.Common.Helper.Http;
using OmidBank.Common.Models.Read.Results;
using OmidBank.Common.UnitTest.Helpers;

namespace OmidBank.Common.UnitTest;

public sealed class HttpHelperTests
{
    private static HttpHelper CreateSut(TestHttpMessageHandler handler) =>
        new(new HttpClient(handler) { BaseAddress = new Uri("https://example.test/") });

    [Fact]
    public async Task Internal_calls_deserialize_result_envelope()
    {
        var handler = new TestHttpMessageHandler
        {
            Responder = _ => new HttpResponseMessage
            {
                Content = new StringContent(JsonConvert.SerializeObject(Result<string>.Success("ok")))
            }
        };

        var sut = CreateSut(handler);
        var result = await sut.GetAsync<string>("path", null, CancellationToken.None);
        result.IsSuccess.Should().BeTrue();
        result.Data.Should().Be("ok");
    }

    [Fact]
    public async Task Internal_calls_handle_empty_invalid_and_exceptions()
    {
        var handler = new TestHttpMessageHandler { Responder = _ => new HttpResponseMessage { Content = new ByteArrayContent([]) } };
        var sut = CreateSut(handler);
        (await sut.GetAsync<string>("p", null, CancellationToken.None)).Error!.Code.Should().Be("EmptyResponse");

        handler.Responder = _ => new HttpResponseMessage { Content = new StringContent("not-json") };
        (await sut.GetAsync<string>("p", null, CancellationToken.None)).Error!.Code.Should().Be("InvalidResponse");

        handler.ExceptionToThrow = new HttpRequestException("down");
        (await sut.GetAsync<string>("p", null, CancellationToken.None)).Error!.Code.Should().Be("Failed");

        handler.ExceptionToThrow = new JsonException("bad");
        (await sut.GetAsync<string>("p", null, CancellationToken.None)).Error!.Code.Should().Be("InvalidResponse");

        handler.ExceptionToThrow = new TaskCanceledException();
        (await sut.GetAsync<string>("p", null, CancellationToken.None)).Error!.Code.Should().Be("Timeout");

        handler.ExceptionToThrow = new TaskCanceledException();
        (await sut.GetAsync<string>("p", null, new CancellationToken(true))).Error!.Code.Should().Be("Cancelled");

        handler.ExceptionToThrow = new InvalidOperationException();
        (await sut.GetAsync<string>("p", null, CancellationToken.None)).Error!.Code.Should().Be("Failed");
    }

    [Fact]
    public async Task All_http_verbs_and_external_paths_are_exercised()
    {
        var handler = new TestHttpMessageHandler
        {
            Responder = req => new HttpResponseMessage
            {
                Content = new StringContent(req.Method == HttpMethod.Get
                    ? JsonConvert.SerializeObject(Result<int>.Success(1))
                    : JsonConvert.SerializeObject(Result<string>.Success("x")))
            }
        };
        var sut = CreateSut(handler);

        (await sut.PostAsync<object, string>("p", new Dictionary<string, string> { ["h"] = "v" }, new { A = 1 }, CancellationToken.None)).IsSuccess.Should().BeTrue();
        (await sut.PutAsync<object, string>("p", null, new { }, CancellationToken.None)).IsSuccess.Should().BeTrue();
        (await sut.PatchAsync<object, string>("p", null, new { }, CancellationToken.None)).IsSuccess.Should().BeTrue();
        (await sut.DeleteAsync<string>("p", null, CancellationToken.None)).IsSuccess.Should().BeTrue();
        (await sut.DeleteAsync<object, string>("p", null, new { }, CancellationToken.None)).IsSuccess.Should().BeTrue();

        handler.Responder = _ => new HttpResponseMessage { Content = new StringContent("raw") };
        (await sut.GetExternalAsync<string>("p", null, CancellationToken.None)).Should().Be("raw");
        (await sut.PostExternalAsync<object, string>("p", null, new { }, CancellationToken.None)).Should().Be("raw");
        (await sut.PutExternalAsync<object, string>("p", null, new { }, CancellationToken.None)).Should().Be("raw");
        (await sut.PatchExternalAsync<object, string>("p", null, new { }, CancellationToken.None)).Should().Be("raw");
        (await sut.DeleteExternalAsync<string>("p", null, CancellationToken.None)).Should().Be("raw");
        (await sut.DeleteExternalAsync<object, string>("p", null, new { }, CancellationToken.None)).Should().Be("raw");
    }

    [Fact]
    public async Task External_calls_throw_on_failure_and_deserialize_variants()
    {
        var handler = new TestHttpMessageHandler
        {
            Responder = _ => new HttpResponseMessage(System.Net.HttpStatusCode.BadRequest) { Content = new StringContent("fail") }
        };
        var sut = CreateSut(handler);
        var act = () => sut.GetExternalAsync<string>("p", null, CancellationToken.None);
        await act.Should().ThrowAsync<HttpRequestException>();

        handler.Responder = _ => new HttpResponseMessage { Content = new StringContent(" ") };
        (await sut.GetExternalAsync<string>("p", null, CancellationToken.None)).Should().Be(" ");
        (await sut.GetExternalAsync<byte[]>("p", null, CancellationToken.None)).Should().BeNull();

        handler.Responder = _ => new HttpResponseMessage { Content = new StringContent("{\"a\":1}") };
        (await sut.GetExternalAsync<Dictionary<string, int>>("p", null, CancellationToken.None))!["a"].Should().Be(1);

        handler.Responder = _ => new HttpResponseMessage { Content = new StringContent("null") };
        var actJson = () => sut.GetExternalAsync<Dictionary<string, int>>("p", null, CancellationToken.None);
        await actJson.Should().ThrowAsync<JsonException>();
    }
}
