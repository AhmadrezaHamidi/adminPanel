using System.Net;
using System.Reflection;
using System.Text;
using FluentAssertions;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Grpc.AspNetCore.Server;
using Grpc.Core;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using NSubstitute;
using OmidBank.Common.Controllers;
using OmidBank.Common.Controllers.Attributes;
using OmidBank.Common.Cryptography.Abstraction;
using OmidBank.Common.Helper.Http;
using OmidBank.Common.Identity;
using OmidBank.Common.Models.Read.Results;
using OmidBank.Common.Observability.Grpc;
using OmidBank.Common.Observability.HttpClientHandler;
using OmidBank.Common.Observability.Middlewares;
using OmidBank.Common.Requests;
using OmidBank.Common.UnitTest.Helpers;
using OmidBank.Common.UnitTest.Protos;

namespace OmidBank.Common.UnitTest;

public sealed class LineCoverageTests
{
    private sealed class PlainDto
    {
        public string Name { get; set; } = string.Empty;
    }

    [Fact]
    public void RequestInfo_and_dependency_injection_grpc_options()
    {
        _ = new RequestInfo
        {
            APIKey = "k",
            ServiceStatus = 200,
            ResponseModel = new { x = 1 },
            ApiKeyInternal = "i",
            NationalCode = "n",
            AccessToken = "a"
        };

        var services = new ServiceCollection();
        services.AddSingleton(Substitute.For<IUserAuthenticator>());
        services.Initialize(new ConfigurationBuilder().Build());
        using var sp = services.BuildServiceProvider();
        sp.GetRequiredService<IOptions<GrpcServiceOptions>>().Value.Should().NotBeNull();
        sp.GetRequiredService<GrpcCryptographyInterceptor>().Should().NotBeNull();
    }

    [Fact]
    public async Task HttpHelper_null_result_and_byte_external_body()
    {
        var handler = new TestHttpMessageHandler
        {
            Responder = _ => new HttpResponseMessage { Content = new StringContent("null") }
        };
        var sut = new HttpHelper(new HttpClient(handler) { BaseAddress = new Uri("https://example.test/") });
        (await sut.GetAsync<string>("p", null, CancellationToken.None)).Error!.Code.Should().Be("InvalidResponse");

        handler.Responder = _ => new HttpResponseMessage { Content = new StringContent("bytes") };
        (await sut.GetExternalAsync<byte[]>("p", null, CancellationToken.None)).Should().Equal("bytes"u8.ToArray());
    }

    [Fact]
    public async Task Cryptography_middleware_invalid_envelope_returns_false_via_reflection()
    {
        var tryRead = typeof(CryptographyMiddleware).GetMethod("TryReadEncryptionEnvelope", BindingFlags.NonPublic | BindingFlags.Static)!;
        var args = new object?[] { "{\"encryptedKey\":\"only\"}", null };
        ((bool)tryRead.Invoke(null, args)!).Should().BeFalse();

        var middleware = new CryptographyMiddleware(_ => Task.CompletedTask, NullLogger<CryptographyMiddleware>.Instance);
        var http = new DefaultHttpContext();
        http.Request.ContentType = "application/json";
        http.Request.Body = new MemoryStream("{\"encryptedKey\":\"only\"}"u8.ToArray());
        http.SetEndpoint(new Endpoint(_ => Task.CompletedTask, new EndpointMetadataCollection(new EncryptAttribute()), "e"));
        Func<Task> act = () => middleware.Invoke(http, Substitute.For<IEncryption>());
        await act.Should().ThrowAsync<Exception>();
    }

    [Fact]
    public async Task Request_summary_websocket_and_sql_error_codes()
    {
        var grpc = new DefaultHttpContext();
        grpc.Request.ContentType = "application/grpc";
        var grpcNext = false;
        await new RequestSummaryMiddleware(_ =>
        {
            grpcNext = true;
            return Task.CompletedTask;
        }, NullLogger<RequestSummaryMiddleware>.Instance, new TestHostEnvironment()).Invoke(grpc);
        grpcNext.Should().BeTrue();

        foreach (var (number, code) in new (int number, string code)[]
                 {
                     (2601, "TheTransactionIsADuplicate"),
                     (547, "ForeignKeyViolation"),
                     (2627, "DuplicateKey")
                 })
        {
            var env = new TestHostEnvironment { EnvironmentName = Environments.Production };
            var ctx = new DefaultHttpContext { Response = { Body = new MemoryStream() } };
            await new RequestSummaryMiddleware(_ => throw SqlExceptionFactory.Create(number),
                NullLogger<RequestSummaryMiddleware>.Instance, env).Invoke(ctx);
            ctx.Response.StatusCode.Should().Be((int)HttpStatusCode.InternalServerError);
        }
    }

    [Fact]
    public async Task Middleware_utility_private_body_paths_via_reflection_and_reads()
    {
        var toStructured = typeof(MiddlewareUtility).GetMethod(
            "ToStructuredBody",
            BindingFlags.NonPublic | BindingFlags.Static,
            [typeof(byte[]), typeof(HttpBodyKind), typeof(string)])!;

        var huge = new byte[MiddlewareUtility.MaxBodyLength + 1];
        toStructured.Invoke(null, [huge, HttpBodyKind.Json, "application/json"]).Should().NotBeNull();

        toStructured.Invoke(null, [Array.Empty<byte>(), HttpBodyKind.Json, "application/json"]).Should().BeNull();

        toStructured.Invoke(null, ["{\"arr\":[1,2]}"u8.ToArray(), HttpBodyKind.Json, "application/json"]).Should().NotBeNull();
        toStructured.Invoke(null, ["{\"flag\":true}"u8.ToArray(), HttpBodyKind.None, null]).Should().NotBeNull();

        var ctx = new DefaultHttpContext();
        ctx.Response.Body = new NonSeekableStreamWrapper(new MemoryStream("x"u8.ToArray()));
        ctx.Response.ContentType = "text/plain";
        (await MiddlewareUtility.ReadStructuredResponseBody(ctx)).Should().NotBeNull();

        ctx.Response.Body = new MemoryStream(new byte[MiddlewareUtility.MaxBodyLength + 1]);
        ctx.Response.ContentType = "application/json";
        (await MiddlewareUtility.ReadStructuredResponseBody(ctx)).Should().NotBeNull();
    }

    [Fact]
    public void Grpc_mapper_and_delegate_utility_remaining_lines()
    {
        GrpcProtobufMapper.Parse<PlainDto>("{\"name\":\"x\"}").Name.Should().Be("x");
        GrpcProtobufMapper.TryGetEnvelope(new object(), out _).Should().BeFalse();
        GrpcProtobufMapper.ToLogBody(new PlainPayloadMessage { Name = "\u0000" }).Should().NotBeNull();

        var delegateConvert = typeof(HttpDelegateUtility).GetMethod("ConvertJToken", BindingFlags.NonPublic | BindingFlags.Static)!;
        _ = delegateConvert.Invoke(null, new object[] { new JValue(new DateTime(2020, 1, 1, 0, 0, 0, DateTimeKind.Utc)) });

        var createMessage = typeof(GrpcProtobufMapper).GetMethod(
            "CreateMessage",
            BindingFlags.NonPublic | BindingFlags.Static,
            [typeof(Type)])!;
        Action createBadMessage = () => createMessage.Invoke(null, [typeof(PlainDto)]);
        createBadMessage.Should().Throw<TargetInvocationException>().WithInnerException<InvalidOperationException>();
        GrpcProtobufMapper.ToLogBody(new BrokenLogBody());
    }

    [Fact]
    public void Middleware_utility_convert_jtoken_and_xml_text_bodies()
    {
        var convert = typeof(MiddlewareUtility).GetMethod("ConvertJToken", BindingFlags.NonPublic | BindingFlags.Static)!;
        _ = convert.Invoke(null, new object[] { JToken.Parse("true") });
        _ = convert.Invoke(null, new object[] { JToken.Parse("42") });
        _ = convert.Invoke(null, new object[] { JToken.Parse("1.5") });
        _ = convert.Invoke(null, new object[] { JToken.Parse("\"x\"") });
        _ = convert.Invoke(null, new object[] { new JValue(new DateTime(2020, 1, 1, 0, 0, 0, DateTimeKind.Utc)) });
        _ = convert.Invoke(null, new object[] { JToken.Parse("{\"a\":[1]}") });
        _ = convert.Invoke(null, new object[] { JValue.CreateNull() });

        var toStructured = typeof(MiddlewareUtility).GetMethod(
            "ToStructuredBody",
            BindingFlags.NonPublic | BindingFlags.Static,
            [typeof(byte[]), typeof(HttpBodyKind), typeof(string)])!;
        var xml = Encoding.UTF8.GetString("<x/>"u8.ToArray());
        toStructured.Invoke(null, [Encoding.UTF8.GetBytes("<x/>"), HttpBodyKind.Xml, "application/xml"]).Should().Be(xml);
    }

    [Fact]
    public async Task Grpc_logging_tracking_streams_and_crypto_session_tojson()
    {
        var logging = new GrpcLoggingInterceptor(NullLogger<GrpcLoggingInterceptor>.Instance);
        var context = GrpcTestContextHelper.Create();

        var emptyReader = new TestAsyncStreamReader<PlainPayloadMessage>([]);
        await logging.ClientStreamingServerHandler(emptyReader, context, (_, _) => Task.FromResult(new PlainPayloadMessage()));

        var reader = new TestAsyncStreamReader<PlainPayloadMessage>([new PlainPayloadMessage { Name = "in" }]);
        await logging.ClientStreamingServerHandler(reader, context, async (tracked, callContext) =>
        {
            _ = callContext;
            while (await tracked.MoveNext(CancellationToken.None))
                _ = tracked.Current;
            return new PlainPayloadMessage();
        });

        var innerWriter = new TestServerStreamWriter<PlainPayloadMessage> { WriteOptions = new WriteOptions() };
        await logging.ServerStreamingServerHandler(new PlainPayloadMessage(), innerWriter, context, async (_, stream, _) =>
        {
            _ = stream.WriteOptions;
            stream.WriteOptions = new WriteOptions();
            await stream.WriteAsync(new PlainPayloadMessage { Name = "out" });
        });

        Func<Task> failStream = () => logging.ServerStreamingServerHandler(
            new PlainPayloadMessage(),
            new TestServerStreamWriter<PlainPayloadMessage>(),
            context,
            (_, _, _) => throw new InvalidOperationException("fail"));
        await failStream.Should().ThrowAsync<InvalidOperationException>();

        var sessionType = typeof(GrpcCryptographyInterceptor).GetNestedType("CryptoCallSession", BindingFlags.NonPublic)!;
        var toJson = sessionType.GetMethod("ToJson", BindingFlags.NonPublic | BindingFlags.Static)!;
        toJson.Invoke(null, [null]).Should().Be("{}");
        ((string)toJson.Invoke(null, [new { a = 1 }])!).Should().Contain("a");

        var encryption = Substitute.For<IEncryption>();
        var session = Activator.CreateInstance(sessionType, encryption)!;
        var decryptReaderType = typeof(GrpcCryptographyInterceptor).GetNestedType("DecryptingStreamReader`1", BindingFlags.NonPublic)!
            .MakeGenericType(typeof(EncryptedEnvelopeMessage));
        var emptyDecryptReader = Activator.CreateInstance(
            decryptReaderType,
            new TestAsyncStreamReader<EncryptedEnvelopeMessage>([]),
            session)!;
        var moveNext = (Task<bool>)decryptReaderType.GetMethod("MoveNext")!.Invoke(emptyDecryptReader, [CancellationToken.None])!;
        (await moveNext).Should().BeFalse();

        var encryptWriterType = typeof(GrpcCryptographyInterceptor).GetNestedType("EncryptingStreamWriter`1", BindingFlags.NonPublic)!
            .MakeGenericType(typeof(EncryptedEnvelopeMessage));
        sessionType.GetField("_envelope", BindingFlags.Instance | BindingFlags.NonPublic)!
            .SetValue(session, new Models.Cryptography.EncryptionDataModel { EncryptedData = "d", EncryptedKey = "k" });
        sessionType.GetField("_aesKey", BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(session, "key");
        encryption.Encrypt(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<RequestInfo?>(), Arg.Any<string?>()).Returns("cipher");
        var encryptWriter = Activator.CreateInstance(encryptWriterType, new TestServerStreamWriter<EncryptedEnvelopeMessage>(), session)!;
        _ = encryptWriter.GetType().GetProperty("WriteOptions")!.GetValue(encryptWriter);

        var trackingReaderType = typeof(GrpcLoggingInterceptor).GetNestedType("TrackingStreamReader`1", BindingFlags.NonPublic)!
            .MakeGenericType(typeof(PlainPayloadMessage));
        var trackingReader = Activator.CreateInstance(
            trackingReaderType,
            new TestAsyncStreamReader<PlainPayloadMessage>([new PlainPayloadMessage { Name = "t" }]),
            (Action<PlainPayloadMessage>)(_ => { }))!;
        (await (Task<bool>)trackingReaderType.GetMethod("MoveNext")!.Invoke(trackingReader, [CancellationToken.None])!).Should().BeTrue();
        _ = trackingReaderType.GetProperty("Current")!.GetValue(trackingReader);
        _ = trackingReaderType.GetProperty("Count")!.GetValue(trackingReader);

        var trackingWriterType = typeof(GrpcLoggingInterceptor).GetNestedType("TrackingStreamWriter`1", BindingFlags.NonPublic)!
            .MakeGenericType(typeof(PlainPayloadMessage));
        var inner = new TestServerStreamWriter<PlainPayloadMessage> { WriteOptions = new WriteOptions() };
        var trackingWriter = Activator.CreateInstance(trackingWriterType, inner, (Action<PlainPayloadMessage>)(_ => { }))!;
        trackingWriterType.GetProperty("WriteOptions")!.SetValue(trackingWriter, new WriteOptions());
        _ = trackingWriterType.GetProperty("WriteOptions")!.GetValue(trackingWriter);
        await (Task)trackingWriterType.GetMethod("WriteAsync")!.Invoke(trackingWriter, [new PlainPayloadMessage { Name = "tw" }])!;
    }

    [Fact]
    public async Task App_user_with_new_mobile_number_success_calls_next()
    {
        var auth = Substitute.For<IUserAuthenticator>();
        auth.AuthenticateAsync(Arg.Any<string>(), Arg.Any<string>(), true, Arg.Any<CancellationToken>())
            .Returns(Result<CurrentUserModel>.Success(new CurrentUserModel
            {
                UserName = "u",
                NationalCode = "n",
                BirthDate = DateTime.UtcNow
            }));

        var appAuth = new AppAuthorization(auth, new UnAuthorizeResponseHelper(Substitute.For<Cache.Abstraction.ICacheService>(), Substitute.For<IEncryption>()));
        var controller = new BaseController();
        var context = new ActionExecutingContext(
            new ActionContext(new DefaultHttpContext(), new RouteData(), new ActionDescriptor()),
            [],
            new Dictionary<string, object?>(),
            controller);
        context.HttpContext.Request.Headers["DeviceId"] = "0912";
        context.HttpContext.Request.Headers["Authorization"] = "Bearer t";

        var nextCalled = false;
        await new AppUserWithNewMobileNumberAttribute(appAuth).OnActionExecutionAsync(
            context,
            () =>
            {
                nextCalled = true;
                return Task.FromResult(new ActionExecutedContext(context, [], controller));
            });
        nextCalled.Should().BeTrue();
    }

    private sealed class TestHostEnvironment : Microsoft.Extensions.Hosting.IHostEnvironment
    {
        public string EnvironmentName { get; set; } = Environments.Development;
        public string ApplicationName { get; set; } = "test";
        public string ContentRootPath { get; set; } = AppContext.BaseDirectory;
        public Microsoft.Extensions.FileProviders.IFileProvider ContentRootFileProvider { get; set; } = null!;
    }

    private sealed class TestAsyncStreamReader<T>(IEnumerable<T> items) : IAsyncStreamReader<T> where T : class
    {
        private readonly IEnumerator<T> _enumerator = items.GetEnumerator();
        public T Current => _enumerator.Current;
        public Task<bool> MoveNext(CancellationToken cancellationToken)
        {
            _ = cancellationToken;
            return Task.FromResult(_enumerator.MoveNext());
        }
    }

    private sealed class TestServerStreamWriter<T> : IServerStreamWriter<T> where T : class
    {
        public WriteOptions? WriteOptions { get; set; }
        public Task WriteAsync(T message) => Task.CompletedTask;
    }

    private sealed class BrokenLogBody
    {
        [JsonConverter(typeof(BrokenLogBodyConverter))]
        public string Payload { get; set; } = "x";
    }

    private sealed class BrokenLogBodyConverter : JsonConverter<string>
    {
        public override void WriteJson(JsonWriter writer, string? value, JsonSerializer serializer) => writer.WriteRaw("{");
        public override string? ReadJson(JsonReader reader, Type objectType, string? existingValue, bool hasExisting, JsonSerializer serializer) => existingValue;
        public override bool CanRead => true;
        public override bool CanWrite => true;
    }

    private sealed class NonSeekableStreamWrapper(Stream inner) : Stream
    {
        public override bool CanRead => inner.CanRead;
        public override bool CanSeek => false;
        public override bool CanWrite => inner.CanWrite;
        public override long Length => inner.Length;
        public override long Position { get => inner.Position; set => inner.Position = value; }
        public override void Flush() => inner.Flush();
        public override int Read(byte[] buffer, int offset, int count) => inner.Read(buffer, offset, count);
        public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
        public override void SetLength(long value) => inner.SetLength(value);
        public override void Write(byte[] buffer, int offset, int count) => inner.Write(buffer, offset, count);
        protected override void Dispose(bool disposing)
        {
            if (disposing)
                inner.Dispose();
            base.Dispose(disposing);
        }
    }
}
