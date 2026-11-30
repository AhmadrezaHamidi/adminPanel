using FluentAssertions;
using Grpc.Core;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using OmidBank.Common.Controllers.Attributes;
using OmidBank.Common.Cryptography;
using OmidBank.Common.Observability.Grpc;
using OmidBank.Common.UnitTest.Helpers;
using OmidBank.Common.UnitTest.Protos;

namespace OmidBank.Common.UnitTest;

public sealed class GrpcInterceptorTests
{
    [Fact]
    public async Task GrpcLoggingInterceptor_logs_unary_success_and_failures()
    {
        var interceptor = new GrpcLoggingInterceptor(NullLogger<GrpcLoggingInterceptor>.Instance);
        var context = GrpcTestContextHelper.Create();

        var ok = await interceptor.UnaryServerHandler(
            new PlainPayloadMessage { Name = "a" },
            context,
            (_, _) => Task.FromResult(new PlainPayloadMessage { Name = "b" }));
        ok.Name.Should().Be("b");

        Func<Task> actCancel = () => interceptor.UnaryServerHandler<PlainPayloadMessage, PlainPayloadMessage>(
            new PlainPayloadMessage(), GrpcTestContextHelper.Create(), (_, _) => throw new OperationCanceledException());
        await actCancel.Should().ThrowAsync<OperationCanceledException>();

        Func<Task> actDeadline = () => interceptor.UnaryServerHandler<PlainPayloadMessage, PlainPayloadMessage>(
            new PlainPayloadMessage(), GrpcTestContextHelper.Create(), (_, _) => throw new RpcException(new Status(StatusCode.DeadlineExceeded, "late")));
        await actDeadline.Should().ThrowAsync<RpcException>();

        Func<Task> actFail = () => interceptor.UnaryServerHandler<PlainPayloadMessage, PlainPayloadMessage>(
            new PlainPayloadMessage(), GrpcTestContextHelper.Create(), (_, _) => throw new InvalidOperationException("x"));
        await actFail.Should().ThrowAsync<InvalidOperationException>();
    }

    [Fact]
    public async Task GrpcLoggingInterceptor_logs_streaming_variants()
    {
        var interceptor = new GrpcLoggingInterceptor(NullLogger<GrpcLoggingInterceptor>.Instance);
        var context = GrpcTestContextHelper.Create();

        var reader = new TestAsyncStreamReader<PlainPayloadMessage>([new PlainPayloadMessage { Name = "1" }]);
        var clientResult = await interceptor.ClientStreamingServerHandler(reader, context, (_, _) => Task.FromResult(new PlainPayloadMessage { Name = "out" }));
        clientResult.Name.Should().Be("out");

        var writer = new TestServerStreamWriter<PlainPayloadMessage>();
        await interceptor.ServerStreamingServerHandler(new PlainPayloadMessage { Name = "in" }, writer, context, async (_, stream, _) =>
        {
            await stream.WriteAsync(new PlainPayloadMessage { Name = "s" });
        });
        writer.Messages.Should().HaveCount(1);

        var duplexReader = new TestAsyncStreamReader<PlainPayloadMessage>([new PlainPayloadMessage { Name = "d" }]);
        var duplexWriter = new TestServerStreamWriter<PlainPayloadMessage>();
        await interceptor.DuplexStreamingServerHandler(duplexReader, duplexWriter, context, async (_, stream, _) =>
        {
            await stream.WriteAsync(new PlainPayloadMessage { Name = "dx" });
        });
        duplexWriter.Messages.Should().HaveCount(1);

        var failReader = new TestAsyncStreamReader<PlainPayloadMessage>([new PlainPayloadMessage { Name = "d" }]);
        Func<Task> act = () => interceptor.ClientStreamingServerHandler<PlainPayloadMessage, PlainPayloadMessage>(
            failReader, context, (_, _) => throw new InvalidOperationException("x"));
        await act.Should().ThrowAsync<InvalidOperationException>();
    }

    [Fact]
    public async Task GrpcCryptographyInterceptor_passthrough_without_encrypt_metadata()
    {
        var http = new DefaultHttpContext();
        var interceptor = new GrpcCryptographyInterceptor();
        var response = await interceptor.UnaryServerHandler(
            new PlainPayloadMessage { Name = "a" },
            HttpServerCallContextFactory.Create(http),
            (_, _) => Task.FromResult(new PlainPayloadMessage { Name = "b" }));
        response.Name.Should().Be("b");
    }

    private sealed class TestAsyncStreamReader<T>(IEnumerable<T> items) : IAsyncStreamReader<T> where T : class
    {
        private readonly IEnumerator<T> _enumerator = items.GetEnumerator();
        public T Current => _enumerator.Current;
        public Task<bool> MoveNext(CancellationToken cancellationToken) => Task.FromResult(_enumerator.MoveNext());
    }

    private sealed class TestServerStreamWriter<T> : IServerStreamWriter<T> where T : class
    {
        public List<T> Messages { get; } = [];
        public WriteOptions? WriteOptions { get; set; }
        public Task WriteAsync(T message)
        {
            Messages.Add(message);
            return Task.CompletedTask;
        }
    }
}
