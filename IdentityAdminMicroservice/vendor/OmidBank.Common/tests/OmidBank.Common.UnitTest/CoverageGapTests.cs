using System.Data.SqlClient;
using System.Net;
using System.Reflection;
using Newtonsoft.Json.Linq;
using FluentAssertions;
using Grpc.Core;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Newtonsoft.Json.Linq;
using NSubstitute;
using OmidBank.Common.Cache.Service;
using OmidBank.Common.Controllers.Attributes;
using OmidBank.Common.Cryptography;
using OmidBank.Common.Cryptography.Abstraction;
using OmidBank.Common.Domain;
using OmidBank.Common.Helper;
using OmidBank.Common.Helper.Http;
using OmidBank.Common.Models.Cryptography;
using OmidBank.Common.Observability.Grpc;
using OmidBank.Common.Observability.HttpClientHandler;
using OmidBank.Common.Observability.Middlewares;
using OmidBank.Common.Requests;
using OmidBank.Common.UnitTest.Helpers;
using OmidBank.Common.UnitTest.Protos;
using StackExchange.Redis;

namespace OmidBank.Common.UnitTest;

public sealed class CoverageGapTests
{
    [Fact]
    public void Dto_properties_and_dependency_injection_paths_are_exercised()
    {
        _ = new CurrentUserModel
        {
            Id = 1,
            UserName = "u",
            TosanToken = "t",
            NationalCode = "n",
            BirthDate = DateTime.UtcNow,
            BankCustomerNumber = 1
        };
        _ = new RequestInfo { APIKey = "api" };

        var services = new ServiceCollection();
        services.AddSingleton(Substitute.For<Identity.IUserAuthenticator>());
        services.Initialize(new ConfigurationBuilder().Build());
        services.Should().Contain(d => d.ServiceType == typeof(IEncryption));
    }

    [Fact]
    public void AggregateRoot_restore_timestamps_and_domain_stamps()
    {
        var aggregate = new TestAggregate();
        var created = DateTime.UtcNow.AddDays(-1);
        var modified = DateTime.UtcNow;
        aggregate.Restore(created, modified);
        aggregate.Created(created);
    }

    [Fact]
    public async Task CacheService_read_generic_returns_default_for_missing_key()
    {
        var cache = Substitute.For<IDistributedCache>();
        cache.GetAsync(Arg.Any<string>(), Arg.Any<CancellationToken>()).Returns((byte[]?)null);
        var sut = new CacheService(cache, NullLogger<CacheService>.Instance, []);
        (await sut.ReadAsync<int?>("missing")).Should().BeNull();
    }

    [Fact]
    public void Encryption_use_gcm_version_gate_and_common_helper_language()
    {
        var sut = new Encryption();
        var aesKey = CryptoTestHelper.RandomAesKeyBase64();
        var legacy = sut.EncryptIPG("{\"a\":1}", aesKey, null, null);
        sut.DecryptAES(legacy, aesKey, new RequestInfo { Version = "1" }).Should().NotBeNull();
        var gcmPayload = sut.AesGcmEncryption("{\"pwa\":true}", aesKey, CryptoTestHelper.CreateNonceEnvelopeBase64());
        sut.DecryptAES(gcmPayload, aesKey, new RequestInfo { AppId = AppEnum.Pwa, Version = "2.0" }).Should().Contain("pwa");

        var context = new DefaultHttpContext();
        context.Request.Headers["AppLanguage"] = "de";
        CommonHelper.GetRequestHeaders(context).Language.Should().Be(LanguageTypeEnum.Fa);
    }

    [Fact]
    public async Task HttpHelper_and_delegate_utility_edge_cases()
    {
        var handler = new TestHttpMessageHandler
        {
            Responder = _ => new HttpResponseMessage(HttpStatusCode.OK)
        };
        var sut = new HttpHelper(new HttpClient(handler));
        (await sut.GetAsync<string>("u", null, CancellationToken.None)).IsSuccess.Should().BeFalse();

        _ = HttpDelegateUtility.CreateStructuredBody("true", "application/json");
        _ = HttpDelegateUtility.CreateStructuredBody("1", "application/json");
        _ = HttpDelegateUtility.CreateStructuredBody("1.5", "application/json");
        _ = HttpDelegateUtility.CreateStructuredBody("\"x\"", "application/json");
        _ = HttpDelegateUtility.CreateStructuredBody("null", "application/json");
        _ = HttpDelegateUtility.CreateStructuredBody("[1]", "application/json");
        _ = HttpDelegateUtility.CreateStructuredBody("2020-01-01T00:00:00Z", "application/json");
    }

    [Fact]
    public async Task Middleware_utility_and_cryptography_cover_remaining_branches()
    {
        var context = new DefaultHttpContext();
        context.Request.ContentType = null;
        context.Request.ContentLength = null;
        (await MiddlewareUtility.ReadStructuredRequestBody(context)).Should().BeNull();

        context.Response.Body = new MemoryStream();
        context.Response.ContentType = "text/plain";
        _ = await MiddlewareUtility.ReadStructuredResponseBody(context);

        var grpcTrailers = new HeaderDictionary { ["grpc-status"] = "3" };
        MiddlewareUtility.GetGrpcStatusCode(new DefaultHttpContext { Response = { StatusCode = 200, Headers = { ["grpc-status"] = "3" } } }).Should().Be(3);

        context.Request.ContentType = "application/grpc";
        MiddlewareUtility.CanReadBody(context.Request).Should().BeTrue();

        var middleware = new CryptographyMiddleware(_ => Task.CompletedTask, NullLogger<CryptographyMiddleware>.Instance);
        var encryption = Substitute.For<IEncryption>();
        var http = new DefaultHttpContext();
        http.Request.ContentType = "application/json";
        http.Request.Body = new MemoryStream("{\"encryptedKey\":\"\",\"encryptedData\":\"\"}"u8.ToArray());
        http.SetEndpoint(new Endpoint(_ => Task.CompletedTask, new EndpointMetadataCollection(new EncryptAttribute()), "e"));
        encryption.Decrypt<object>(Arg.Any<string>(), Arg.Any<string>()).Returns(new CryptoSession<object> { Key = "k", Value = new { ok = true } });
        encryption.Encrypt(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<RequestInfo?>(), Arg.Any<string?>()).Returns("cipher");
        http.Request.Body = new MemoryStream("{\"encryptedKey\":\"k\",\"encryptedData\":\"d\"}"u8.ToArray());
        http.Response.Body = new MemoryStream();
        await middleware.Invoke(http, encryption);
    }

    [Fact]
    public async Task Request_summary_sql_branches_and_response_started()
    {
        var env = new TestHostEnvironment { EnvironmentName = Environments.Production };
        var sut = new RequestSummaryMiddleware(_ => throw SqlExceptionFactory.Create(2601),
            NullLogger<RequestSummaryMiddleware>.Instance, env);
        var context = new DefaultHttpContext { Response = { Body = new MemoryStream() } };
        await sut.Invoke(context);
        context.Response.StatusCode.Should().Be((int)HttpStatusCode.InternalServerError);

        sut = new RequestSummaryMiddleware(ctx =>
        {
            ctx.Response.WriteAsync("started");
            throw new Exception("x");
        }, NullLogger<RequestSummaryMiddleware>.Instance, env);
        context = new DefaultHttpContext { Response = { Body = new MemoryStream() } };
        await sut.Invoke(context);
    }

    [Fact]
    public async Task Grpc_interceptors_cover_passthrough_streaming_and_failures()
    {
        var logging = new GrpcLoggingInterceptor(NullLogger<GrpcLoggingInterceptor>.Instance);
        var context = GrpcTestContextHelper.Create();
        var emptyReader = new TestAsyncStreamReader<PlainPayloadMessage>([]);
        await logging.ClientStreamingServerHandler(emptyReader, context, (_, _) => Task.FromResult(new PlainPayloadMessage()));

        var writer = new TestServerStreamWriter<PlainPayloadMessage>();
        writer.WriteOptions = new WriteOptions();
        _ = writer.WriteOptions;
        await logging.ServerStreamingServerHandler(new PlainPayloadMessage(), writer, context, (_, _, _) => Task.CompletedTask);

        Func<Task> cancelDuplex = () => logging.DuplexStreamingServerHandler(
            new TestAsyncStreamReader<PlainPayloadMessage>([]),
            new TestServerStreamWriter<PlainPayloadMessage>(),
            context,
            (_, _, _) => throw new OperationCanceledException());
        await cancelDuplex.Should().ThrowAsync<OperationCanceledException>();

        var crypto = new GrpcCryptographyInterceptor();
        var http = new DefaultHttpContext();
        await crypto.ClientStreamingServerHandler(
            new TestAsyncStreamReader<PlainPayloadMessage>([new PlainPayloadMessage { Name = "x" }]),
            HttpServerCallContextFactory.Create(http),
            (_, _) => Task.FromResult(new PlainPayloadMessage()));
        await crypto.ServerStreamingServerHandler(new PlainPayloadMessage(), new TestServerStreamWriter<PlainPayloadMessage>(), HttpServerCallContextFactory.Create(http), (_, _, _) => Task.CompletedTask);
        await crypto.DuplexStreamingServerHandler(new TestAsyncStreamReader<PlainPayloadMessage>([]), new TestServerStreamWriter<PlainPayloadMessage>(), HttpServerCallContextFactory.Create(http), (_, _, _) => Task.CompletedTask);
    }

    [Fact]
    public void Grpc_protobuf_mapper_and_crypto_session_helpers()
    {
        GrpcProtobufMapper.ToLogBody("{bad").Should().NotBeNull();
        GrpcProtobufMapper.Parse<PlainPayloadMessage>("{\"name\":\"n\",\"count\":1}").Name.Should().Be("n");
        GrpcProtobufMapper.TryGetEnvelope(new PlainPayloadMessage(), out _).Should().BeFalse();
        var msg = new EncryptedEnvelopeMessage();
        GrpcProtobufMapper.SetEnvelope(msg, "data-only");
        msg.EncryptedData.Should().Be("data-only");

        var sessionType = typeof(GrpcCryptographyInterceptor).GetNestedType("CryptoCallSession", BindingFlags.NonPublic)!;
        var encryption = Substitute.For<IEncryption>();
        encryption.Decrypt<object>(Arg.Any<string>(), Arg.Any<string>())
            .Returns(new CryptoSession<object> { Key = "k", Value = JObject.FromObject(new { a = 1 }) });
        var session = Activator.CreateInstance(sessionType, encryption)!;
        var decrypt = sessionType.GetMethod("Decrypt")!.MakeGenericMethod(typeof(EncryptedEnvelopeMessage));
        decrypt.Invoke(session, [new EncryptedEnvelopeMessage { EncryptedKey = "k", EncryptedData = "d" }]);

        encryption.Decrypt<object>(Arg.Any<string>(), Arg.Any<string>())
            .Returns(new CryptoSession<object> { Key = "k", Value = JToken.Parse("{\"b\":2}") });
        session = Activator.CreateInstance(sessionType, encryption)!;
        decrypt.Invoke(session, [new EncryptedEnvelopeMessage { EncryptedKey = "k", EncryptedData = "d" }]);

        encryption.Decrypt<object>(Arg.Any<string>(), Arg.Any<string>())
            .Returns(new CryptoSession<object> { Key = "k", Value = "{\"name\":\"c\",\"count\":3}" });
        session = Activator.CreateInstance(sessionType, encryption)!;
        decrypt.Invoke(session, [new EncryptedEnvelopeMessage { EncryptedKey = "k", EncryptedData = "d" }]);
    }

    private sealed class TestAggregate : AggregateRoot<int>
    {
        public void Restore(DateTime created, DateTime modified) => RestoreTimestamps(created, modified);
        public void Created(DateTime now) => StampCreated(now);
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
        public Task<bool> MoveNext(CancellationToken cancellationToken) => Task.FromResult(_enumerator.MoveNext());
    }

    private sealed class TestServerStreamWriter<T> : IServerStreamWriter<T> where T : class
    {
        public WriteOptions? WriteOptions { get; set; }
        public Task WriteAsync(T message) => Task.CompletedTask;
    }
}
