using FluentAssertions;
using NSubstitute;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using OmidBank.Common.Controllers.Attributes;
using OmidBank.Common.Cryptography;
using OmidBank.Common.Observability.Middlewares;
using OmidBank.Common.UnitTest.Helpers;

namespace OmidBank.Common.UnitTest;

public sealed class CryptographyMiddlewareTests
{
    [Fact]
    public async Task Invoke_skips_when_not_encrypted_or_binary()
    {
        var called = false;
        RequestDelegate next = _ =>
        {
            called = true;
            return Task.CompletedTask;
        };
        var sut = new CryptographyMiddleware(next, NullLogger<CryptographyMiddleware>.Instance);
        var context = new DefaultHttpContext();
        var encryption = new Encryption();
        context.RequestServices = new ServiceCollection().AddSingleton<Cryptography.Abstraction.IEncryption>(encryption).BuildServiceProvider();

        await sut.Invoke(context, encryption);
        called.Should().BeTrue();

        called = false;
        context.SetEndpoint(new Endpoint(_ => Task.CompletedTask, new EndpointMetadataCollection(new EncryptAttribute()), "e"));
        context.Request.ContentType = "multipart/form-data";
        await sut.Invoke(context, context.RequestServices.GetRequiredService<Cryptography.Abstraction.IEncryption>());
        called.Should().BeTrue();
    }

    [Fact]
    public async Task Invoke_decrypts_and_encrypts_json_payload()
    {
        var encryption = NSubstitute.Substitute.For<Cryptography.Abstraction.IEncryption>();
        encryption.Decrypt<object>(Arg.Any<string>(), Arg.Any<string>())
            .Returns(new Cryptography.CryptoSession<object> { Key = "k", Value = new { name = "in" } });
        encryption.Encrypt(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<Requests.RequestInfo?>(), Arg.Any<string?>())
            .Returns("cipher");

        var body = """{"encryptedKey":"k","encryptedData":"d"}""";
        var context = new DefaultHttpContext();
        var responseStream = new MemoryStream();
        context.Response.Body = responseStream;
        context.Request.Body = new MemoryStream(System.Text.Encoding.UTF8.GetBytes(body));
        context.Request.ContentType = "application/json";
        context.SetEndpoint(new Endpoint(_ => Task.CompletedTask, new EndpointMetadataCollection(new EncryptAttribute()), "e"));

        var sut = new CryptographyMiddleware(async inner =>
        {
            inner.Response.ContentType = "application/json";
            await inner.Response.WriteAsync("{\"out\":true}");
        }, NullLogger<CryptographyMiddleware>.Instance);

        await sut.Invoke(context, encryption);
        responseStream.Length.Should().BeGreaterThan(0);
    }

    [Fact]
    public async Task Invoke_logs_when_body_invalid()
    {
        var context = new DefaultHttpContext();
        context.Request.Body = new MemoryStream("{bad"u8.ToArray());
        context.Request.ContentType = "application/json";
        context.SetEndpoint(new Endpoint(_ => Task.CompletedTask, new EndpointMetadataCollection(new EncryptAttribute()), "e"));
        var encryption = new Encryption();
        context.RequestServices = new ServiceCollection().AddSingleton<Cryptography.Abstraction.IEncryption>(encryption).BuildServiceProvider();

        var sut = new CryptographyMiddleware(_ => Task.CompletedTask, NullLogger<CryptographyMiddleware>.Instance);
        var act = () => sut.Invoke(context, encryption);
        await act.Should().ThrowAsync<Exception>();
    }
}
