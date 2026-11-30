using FluentAssertions;
using Grpc.Core;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using OmidBank.Common.Controllers.Attributes;
using OmidBank.Common.Cryptography;
using OmidBank.Common.Cryptography.Abstraction;
using OmidBank.Common.Observability.Grpc;
using OmidBank.Common.UnitTest.Helpers;
using OmidBank.Common.UnitTest.Protos;

namespace OmidBank.Common.UnitTest;

public sealed class GrpcCryptographyInterceptorTests
{
    [Fact]
    public async Task Unary_encrypts_and_decrypts_with_http_context()
    {
        var encryption = new Encryption();
        var http = CreateHttpContext(encryption, withEncrypt: true);
        var aesKey = CryptoTestHelper.RandomAesKeyBase64();
        var envelopeSource = CryptoTestHelper.CreateNonceEnvelopeBase64();
        var encryptedData = encryption.AesGcmEncryption("{\"name\":\"req\"}", aesKey, envelopeSource);
        var encryptedKey = CryptoTestHelper.RsaEncryptWithPrivateKeyPem(CryptoTestHelper.ReadPrivateKeyPem(), aesKey);
        var request = new EncryptedEnvelopeMessage { EncryptedData = encryptedData, EncryptedKey = encryptedKey };

        var interceptor = new GrpcCryptographyInterceptor();
        var response = await interceptor.UnaryServerHandler(
            request,
            HttpServerCallContextFactory.Create(http),
            (_, _) => Task.FromResult(new EncryptedEnvelopeMessage { EncryptedData = "x", EncryptedKey = "y" }));

        response.EncryptedData.Should().NotBeNullOrWhiteSpace();
    }

    [Fact]
    public async Task Streaming_handlers_cover_encrypted_paths()
    {
        var encryption = new Encryption();
        var http = CreateHttpContext(encryption, withEncrypt: true);
        var context = HttpServerCallContextFactory.Create(http);
        var interceptor = new GrpcCryptographyInterceptor();

        var aesKey = CryptoTestHelper.RandomAesKeyBase64();
        var envelopeSource = CryptoTestHelper.CreateNonceEnvelopeBase64();
        var encryptedData = encryption.AesGcmEncryption("{\"name\":\"req\"}", aesKey, envelopeSource);
        var encryptedKey = CryptoTestHelper.RsaEncryptWithPrivateKeyPem(CryptoTestHelper.ReadPrivateKeyPem(), aesKey);
        var request = new EncryptedEnvelopeMessage { EncryptedData = encryptedData, EncryptedKey = encryptedKey };

        var clientResult = await interceptor.ClientStreamingServerHandler(
            new TestAsyncStreamReader<EncryptedEnvelopeMessage>([request]),
            context,
            async (stream, _) =>
            {
                await stream.MoveNext(CancellationToken.None);
                return new EncryptedEnvelopeMessage { EncryptedData = "x", EncryptedKey = "y" };
            });
        clientResult.EncryptedData.Should().NotBeNullOrWhiteSpace();

        await interceptor.ServerStreamingServerHandler(
            request,
            new TestServerStreamWriter<EncryptedEnvelopeMessage>(),
            HttpServerCallContextFactory.Create(http),
            async (_, stream, _) => await stream.WriteAsync(new EncryptedEnvelopeMessage { EncryptedData = "x", EncryptedKey = "y" }));

        await interceptor.DuplexStreamingServerHandler(
            new TestAsyncStreamReader<EncryptedEnvelopeMessage>([request]),
            new TestServerStreamWriter<EncryptedEnvelopeMessage>(),
            HttpServerCallContextFactory.Create(http),
            async (requestStream, responseStream, _) =>
            {
                await requestStream.MoveNext(CancellationToken.None);
                await responseStream.WriteAsync(new EncryptedEnvelopeMessage { EncryptedData = "x", EncryptedKey = "y" });
            });
    }

    [Fact]
    public async Task Missing_envelope_throws_rpc_exception()
    {
        var encryption = new Encryption();
        var http = CreateHttpContext(encryption, withEncrypt: true);
        var interceptor = new GrpcCryptographyInterceptor();
        var act = () => interceptor.UnaryServerHandler(
            new PlainPayloadMessage { Name = "x" },
            HttpServerCallContextFactory.Create(http),
            (_, _) => Task.FromResult(new PlainPayloadMessage()));
        await act.Should().ThrowAsync<RpcException>();
    }

    private static HttpContext CreateHttpContext(IEncryption encryption, bool withEncrypt)
    {
        var services = new ServiceCollection().AddSingleton(encryption).BuildServiceProvider();
        var http = new DefaultHttpContext { RequestServices = services };
        if (withEncrypt)
            http.SetEndpoint(new Endpoint(_ => Task.CompletedTask, new EndpointMetadataCollection(new EncryptAttribute()), "e"));
        return http;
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
