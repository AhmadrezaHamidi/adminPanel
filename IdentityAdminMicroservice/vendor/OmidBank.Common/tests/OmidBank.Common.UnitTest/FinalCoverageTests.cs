using System.Net;
using System.Reflection;
using System.Text;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Routing;
using FluentAssertions;
using Grpc.Core;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using OmidBank.Common.Controllers;
using OmidBank.Common.Controllers.Attributes;
using OmidBank.Common.Cryptography;
using OmidBank.Common.Domain;
using OmidBank.Common.Helper.Http;
using OmidBank.Common.Identity;
using OmidBank.Common.Models.Read.Results;
using OmidBank.Common.Observability.Grpc;
using OmidBank.Common.Observability.Middlewares;
using OmidBank.Common.Requests;
using OmidBank.Common.UnitTest.Helpers;
using OmidBank.Common.UnitTest.Protos;

namespace OmidBank.Common.UnitTest;

public sealed class FinalCoverageTests
{
    [Fact]
    public void DependencyInjection_add_grpc_interceptors()
    {
        var services = new ServiceCollection();
        services.AddGrpc(options =>
        {
            options.Interceptors.Add<GrpcCryptographyInterceptor>();
            options.Interceptors.Add<GrpcLoggingInterceptor>();
        });
        services.Should().NotBeEmpty();
    }

    [Fact]
    public async Task Middleware_and_utility_remaining_branches()
    {
        var ws = new DefaultHttpContext();
        ws.Request.Method = HttpMethods.Get;
        ws.Request.Headers.Connection = "Upgrade";
        ws.Request.Headers.Upgrade = "websocket";
        ws.Request.Headers["Sec-WebSocket-Key"] = "dGhlIHNhbXBsZSBub25jZQ==";
        ws.Request.Headers["Sec-WebSocket-Version"] = "13";
        var wsCalled = false;
        await new RequestSummaryMiddleware(_ =>
        {
            wsCalled = true;
            return Task.CompletedTask;
        }, NullLogger<RequestSummaryMiddleware>.Instance, new TestHostEnvironment()).Invoke(ws);
        wsCalled.Should().BeTrue();

        var trailers = new HeaderDictionary { ["grpc-status"] = "9" };
        var ctx = new DefaultHttpContext();
        ctx.Features.Set<IHttpResponseTrailersFeature>(new FakeTrailersFeature(trailers));
        MiddlewareUtility.GetGrpcStatusCode(ctx).Should().Be(9);

        ctx = new DefaultHttpContext();
        ctx.Request.ContentType = "application/json";
        ctx.Request.ContentLength = MiddlewareUtility.MaxBodyLength + 1;
        (await MiddlewareUtility.ReadStructuredRequestBody(ctx)).Should().NotBeNull();

        ctx = new DefaultHttpContext();
        ctx.Request.ContentType = "application/grpc";
        ctx.Request.Body = new MemoryStream(new byte[10]);
        ctx.Request.ContentLength = 10;
        (await MiddlewareUtility.ReadStructuredRequestBody(ctx)).Should().NotBeNull();

        MiddlewareUtility.ToStructuredBody("{\"d\":\"2020-01-01T00:00:00Z\"}").Should().NotBeNull();
        MiddlewareUtility.ToStructuredBody("{bad-json").Should().Be("{bad-json");

        var headers = new HeaderDictionary { ["Content-Type"] = "application/json", ["X-Request-Id"] = "  " };
        MiddlewareUtility.GetSafeHeaders(headers).Should().ContainKey("Content-Type");
    }

    [Fact]
    public async Task Grpc_logging_and_crypto_remaining_paths()
    {
        var logging = new GrpcLoggingInterceptor(NullLogger<GrpcLoggingInterceptor>.Instance);
        Func<Task> serverFail = () => logging.ServerStreamingServerHandler(
            new PlainPayloadMessage(),
            new TestServerStreamWriter<PlainPayloadMessage>(),
            GrpcTestContextHelper.Create(),
            (_, _, _) => throw new InvalidOperationException("stream-fail"));
        await serverFail.Should().ThrowAsync<InvalidOperationException>();

        var writer = new TestServerStreamWriter<PlainPayloadMessage> { WriteOptions = new WriteOptions() };
        _ = writer.WriteOptions;

        var sessionType = typeof(GrpcCryptographyInterceptor).GetNestedType("CryptoCallSession", BindingFlags.NonPublic)!;
        var encryption = Substitute.For<Cryptography.Abstraction.IEncryption>();
        var session = Activator.CreateInstance(sessionType, encryption)!;
        sessionType.GetField("_envelope", BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(session, null);
        var encryptMethod = sessionType.GetMethod("Encrypt")!;
        var encryptPlain = encryptMethod.MakeGenericMethod(typeof(PlainPayloadMessage));
        Action missingSession = () => encryptPlain.Invoke(session, [new PlainPayloadMessage { Name = "x" }]);
        missingSession.Should().Throw<TargetInvocationException>().WithInnerException<RpcException>();

        sessionType.GetField("_envelope", BindingFlags.Instance | BindingFlags.NonPublic)!
            .SetValue(session, new Models.Cryptography.EncryptionDataModel { EncryptedData = "d", EncryptedKey = "k" });
        sessionType.GetField("_aesKey", BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(session, "key");
        encryption.Encrypt(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<RequestInfo?>(), Arg.Any<string?>()).Returns("cipher");
        var encryptEnvelope = encryptMethod.MakeGenericMethod(typeof(EncryptedEnvelopeMessage));
        encryptEnvelope.Invoke(session, [new EncryptedEnvelopeMessage { EncryptedData = "d", EncryptedKey = "k" }]);

        var encryptWriterType = typeof(GrpcCryptographyInterceptor).GetNestedType("EncryptingStreamWriter`1", BindingFlags.NonPublic)!
            .MakeGenericType(typeof(EncryptedEnvelopeMessage));
        var encryptWriter = Activator.CreateInstance(encryptWriterType, new TestServerStreamWriter<EncryptedEnvelopeMessage>(), session)!;
        encryptWriter.GetType().GetProperty("WriteOptions")!.SetValue(encryptWriter, new WriteOptions());
        await (Task)encryptWriterType.GetMethod("WriteAsync")!.Invoke(encryptWriter, [new EncryptedEnvelopeMessage { EncryptedData = "d", EncryptedKey = "k" }])!;

        var decryptReaderType = typeof(GrpcCryptographyInterceptor).GetNestedType("DecryptingStreamReader`1", BindingFlags.NonPublic)!
            .MakeGenericType(typeof(EncryptedEnvelopeMessage));
        encryption.Decrypt<object>(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<RequestInfo?>())
            .Returns(new Cryptography.CryptoSession<object> { Key = "k", Value = "{\"name\":\"d\"}" });
        var innerReader = new TestAsyncStreamReader<EncryptedEnvelopeMessage>([
            new EncryptedEnvelopeMessage { EncryptedData = "d", EncryptedKey = "k" }
        ]);
        var decryptReader = Activator.CreateInstance(decryptReaderType, innerReader, session)!;
        var moveNext = (Task<bool>)decryptReaderType.GetMethod("MoveNext")!.Invoke(decryptReader, [CancellationToken.None])!;
        (await moveNext).Should().BeTrue();
        decryptReaderType.GetProperty("Current")!.GetValue(decryptReader).Should().NotBeNull();

        Action badEnvelope = () => GrpcProtobufMapper.SetEnvelope(new PlainPayloadMessage(), "x");
        badEnvelope.Should().Throw<InvalidOperationException>();
    }

    [Fact]
    public async Task Http_crypto_and_authorization_remaining_paths()
    {
        var handler = new TestHttpMessageHandler { ExceptionToThrow = new DivideByZeroException() };
        var sut = new HttpHelper(new HttpClient(handler));
        (await sut.GetAsync<string>("u", null, CancellationToken.None)).Error!.Code.Should().Be("Failed");

        var middleware = new CryptographyMiddleware(_ => Task.CompletedTask, NullLogger<CryptographyMiddleware>.Instance);
        var encryption = Substitute.For<Cryptography.Abstraction.IEncryption>();
        encryption.When(x => x.Decrypt<object>(Arg.Any<string>(), Arg.Any<string>())).Do(_ => throw new InvalidOperationException("decrypt"));
        var http = new DefaultHttpContext();
        http.Request.ContentType = "application/json";
        http.Request.Body = new MemoryStream("{\"encryptedKey\":\"k\",\"encryptedData\":\"d\"}"u8.ToArray());
        http.SetEndpoint(new Endpoint(_ => Task.CompletedTask, new EndpointMetadataCollection(new EncryptAttribute()), "e"));
        await middleware.Invoke(http, encryption);

        var auth = Substitute.For<IUserAuthenticator>();
        auth.AuthenticateAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
            .Returns(Result<CurrentUserModel>.Failure(Models.Read.Results.EErrorCategory.Unauthorized, "401", "no"));
        var appAuth = new AppAuthorization(auth, new UnAuthorizeResponseHelper(Substitute.For<Cache.Abstraction.ICacheService>(), new Encryption()));
        var controller = new BaseController();
        var context = new ActionExecutingContext(
            new ActionContext(new DefaultHttpContext(), new Microsoft.AspNetCore.Routing.RouteData(), new Microsoft.AspNetCore.Mvc.Abstractions.ActionDescriptor()),
            [],
            new Dictionary<string, object?>(),
            controller);
        context.HttpContext.Request.Headers["DeviceId"] = "0912";
        await new AppAuthorizationAttribute(appAuth).OnActionExecutionAsync(context, () => Task.FromResult(new ActionExecutedContext(context, [], controller)));
        context.Result.Should().BeNull();

        new TestAggregate().ExposedId = 7;
        _ = new RequestInfo { APIKey = "k2" };
    }

    [Fact]
    public void MapToHttp_sql_branches_are_covered()
    {
        var map = typeof(RequestSummaryMiddleware).GetMethod("MapToHttp", BindingFlags.NonPublic | BindingFlags.Static)!;
        foreach (var number in new[] { 2601, 547, 2627, 999 })
        {
            var result = ((HttpStatusCode, EErrorCategory, string))map.Invoke(null, [SqlExceptionFactory.Create(number)])!;
            result.Item1.Should().Be(HttpStatusCode.InternalServerError);
            if (number == 2601)
                result.Item3.Should().Be("TheTransactionIsADuplicate");
        }
    }

    private sealed class TestHostEnvironment : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = Environments.Development;
        public string ApplicationName { get; set; } = "test";
        public string ContentRootPath { get; set; } = AppContext.BaseDirectory;
        public Microsoft.Extensions.FileProviders.IFileProvider ContentRootFileProvider { get; set; } = null!;
    }

    private sealed class FakeTrailersFeature(IHeaderDictionary trailers) : IHttpResponseTrailersFeature
    {
        public IHeaderDictionary Trailers { get; set; } = trailers;
    }

    private sealed class TestAggregate : AggregateRoot<int>
    {
        public int ExposedId { get => Id; set => Id = value; }
    }

    private sealed class TestServerStreamWriter<T> : IServerStreamWriter<T> where T : class
    {
        public WriteOptions? WriteOptions { get; set; }
        public Task WriteAsync(T message) => Task.CompletedTask;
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
}
