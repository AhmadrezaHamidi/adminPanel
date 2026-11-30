using FluentAssertions;
using Microsoft.AspNetCore.Http;
using OmidBank.Common.Observability.Middlewares;

namespace OmidBank.Common.UnitTest;

public sealed class MiddlewareUtilityTests
{
    [Fact]
    public void Classify_and_media_type_helpers_cover_all_kinds()
    {
        MiddlewareUtility.GetMediaType("application/json; charset=utf-8").Should().Be("application/json");
        MiddlewareUtility.Classify(null).Should().Be(HttpBodyKind.None);
        MiddlewareUtility.Classify("application/grpc").Should().Be(HttpBodyKind.Grpc);
        MiddlewareUtility.Classify("application/json").Should().Be(HttpBodyKind.Json);
        MiddlewareUtility.Classify("application/x-www-form-urlencoded").Should().Be(HttpBodyKind.Form);
        MiddlewareUtility.Classify("multipart/form-data").Should().Be(HttpBodyKind.Multipart);
        MiddlewareUtility.Classify("application/xml").Should().Be(HttpBodyKind.Xml);
        MiddlewareUtility.Classify("text/plain").Should().Be(HttpBodyKind.Text);
        MiddlewareUtility.Classify("application/octet-stream").Should().Be(HttpBodyKind.Binary);
    }

    [Fact]
    public void Safe_headers_filtering_works_for_both_sources()
    {
        var dict = MiddlewareUtility.GetSafeHeaders(new[]
        {
            new KeyValuePair<string, IEnumerable<string>>("X-Request-Id", ["1"]),
            new KeyValuePair<string, IEnumerable<string>>("Secret", ["x"])
        });
        dict.Should().ContainKey("X-Request-Id");

        var context = new DefaultHttpContext();
        context.Request.Headers["Content-Type"] = "application/json";
        context.Request.Headers["Secret"] = "nope";
        MiddlewareUtility.GetSafeHeaders(context.Request.Headers).Should().ContainKey("Content-Type");
    }

    [Fact]
    public async Task ReadStructured_and_raw_bodies_cover_formats()
    {
        var context = new DefaultHttpContext();
        context.Request.ContentType = "application/json";
        context.Request.Body = new MemoryStream("{\"a\":1}"u8.ToArray());
        context.Request.ContentLength = context.Request.Body.Length;

        var structured = await MiddlewareUtility.ReadStructuredRequestBody(context);
        structured.Should().NotBeNull();
        (await MiddlewareUtility.ReadRequestBodyAsync(context.Request)).Should().Contain("a");

        context.Response.Body = new MemoryStream("{\"b\":2}"u8.ToArray());
        context.Response.ContentType = "application/json";
        (await MiddlewareUtility.ReadStructuredResponseBody(context)).Should().NotBeNull();
        (await MiddlewareUtility.ReadResponseBodyAsync(context.Response)).Should().Contain("b");

        context.Request.ContentType = "application/x-www-form-urlencoded";
        context.Request.Body = new MemoryStream("a=1&b=2"u8.ToArray());
        (await MiddlewareUtility.ReadStructuredRequestBody(context)).Should().NotBeNull();

        context.Request.ContentType = "multipart/form-data";
        (await MiddlewareUtility.ReadStructuredRequestBody(context)).Should().NotBeNull();

        context.Request.ContentType = "application/octet-stream";
        context.Request.Body = new MemoryStream([1, 2, 3]);
        (await MiddlewareUtility.ReadStructuredRequestBody(context)).Should().NotBeNull();
    }

    [Fact]
    public void Grpc_status_and_buffer_rules()
    {
        var context = new DefaultHttpContext();
        context.Request.ContentType = "application/grpc";
        MiddlewareUtility.IsGrpc(context).Should().BeTrue();
        MiddlewareUtility.ShouldBufferResponse(context).Should().BeFalse();

        context.Request.ContentType = "application/json";
        context.Request.Headers.Accept = "text/event-stream";
        MiddlewareUtility.ShouldBufferResponse(context).Should().BeFalse();

        context.Request.Headers.Accept = "application/json";
        MiddlewareUtility.ShouldBufferResponse(context).Should().BeTrue();

        context.Response.Headers["grpc-status"] = "7";
        MiddlewareUtility.GetGrpcStatusCode(context).Should().Be(7);
        context.Response.StatusCode = 500;
        context.Response.Headers.Remove("grpc-status");
        MiddlewareUtility.GetGrpcStatusCode(context).Should().Be(2);
    }

    [Fact]
    public void CanReadBody_and_normalize_json()
    {
        var request = new DefaultHttpContext().Request;
        request.ContentType = "application/json";
        MiddlewareUtility.CanReadBody(request).Should().BeTrue();
        request.ContentLength = 0;
        MiddlewareUtility.CanReadBody(request).Should().BeFalse();

        var response = new DefaultHttpContext().Response;
        response.ContentType = "text/plain";
        MiddlewareUtility.CanReadBody(response).Should().BeTrue();

        MiddlewareUtility.NormalizeJsonUnicode("{\"a\":\"\\u062a\"}").Should().Contain("a");
        MiddlewareUtility.NormalizeJsonUnicode("not-json").Should().Be("not-json");
        MiddlewareUtility.ToStructuredBody("{\"x\":1}").Should().NotBeNull();
    }
}
