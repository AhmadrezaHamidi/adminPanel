// این فایل در کدهای ارسالی نبود؛ از OmidBank.Common 0.0.14-order.1 (AdminPanelMicroservice/nupkgs) بازنویسی شد تا پروژه Build شود.
using Google.Protobuf;
using Grpc.AspNetCore.Server;
using Grpc.Core;
using Grpc.Core.Interceptors;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using OmidBank.Common.Controllers.Attributes;
using OmidBank.Common.Cryptography.Abstraction;
using OmidBank.Common.Models.Cryptography;

namespace OmidBank.Common.Observability.Grpc;

/// <summary>برای متدهای gRPC که [Encrypt] دارند، درخواست را رمزگشایی و پاسخ را رمز می‌کند.</summary>
public sealed class GrpcCryptographyInterceptor : Interceptor
{
    public override Task<TResponse> UnaryServerHandler<TRequest, TResponse>(
        TRequest request, ServerCallContext context, UnaryServerMethod<TRequest, TResponse> continuation)
    {
        if (!RequiresEncryption(context))
            return continuation(request, context);

        return HandleUnaryAsync(request, context, continuation);
    }

    public override Task<TResponse> ClientStreamingServerHandler<TRequest, TResponse>(
        IAsyncStreamReader<TRequest> requestStream, ServerCallContext context, ClientStreamingServerMethod<TRequest, TResponse> continuation)
    {
        if (!RequiresEncryption(context))
            return continuation(requestStream, context);

        return HandleClientStreamingAsync(new CryptoCallSession(ResolveEncryption(context)), requestStream, context, continuation);
    }

    public override Task ServerStreamingServerHandler<TRequest, TResponse>(
        TRequest request, IServerStreamWriter<TResponse> responseStream, ServerCallContext context, ServerStreamingServerMethod<TRequest, TResponse> continuation)
    {
        if (!RequiresEncryption(context))
            return continuation(request, responseStream, context);

        var session = new CryptoCallSession(ResolveEncryption(context));
        return continuation(session.Decrypt(request), new EncryptingStreamWriter<TResponse>(responseStream, session), context);
    }

    public override Task DuplexStreamingServerHandler<TRequest, TResponse>(
        IAsyncStreamReader<TRequest> requestStream, IServerStreamWriter<TResponse> responseStream, ServerCallContext context,
        DuplexStreamingServerMethod<TRequest, TResponse> continuation)
    {
        if (!RequiresEncryption(context))
            return continuation(requestStream, responseStream, context);

        var session = new CryptoCallSession(ResolveEncryption(context));
        return continuation(
            new DecryptingStreamReader<TRequest>(requestStream, session),
            new EncryptingStreamWriter<TResponse>(responseStream, session),
            context);
    }

    private static async Task<TResponse> HandleUnaryAsync<TRequest, TResponse>(
        TRequest request, ServerCallContext context, UnaryServerMethod<TRequest, TResponse> continuation)
        where TRequest : class where TResponse : class
    {
        var session = new CryptoCallSession(ResolveEncryption(context));
        var response = await continuation(session.Decrypt(request), context);
        return session.Encrypt(response);
    }

    private static async Task<TResponse> HandleClientStreamingAsync<TRequest, TResponse>(
        CryptoCallSession session, IAsyncStreamReader<TRequest> requestStream, ServerCallContext context,
        ClientStreamingServerMethod<TRequest, TResponse> continuation)
        where TRequest : class where TResponse : class
    {
        var response = await continuation(new DecryptingStreamReader<TRequest>(requestStream, session), context);
        return session.Encrypt(response);
    }

    private static bool RequiresEncryption(ServerCallContext context) =>
        context.GetHttpContext().GetEndpoint()?.Metadata.GetMetadata<EncryptAttribute>() is not null;

    private static IEncryption ResolveEncryption(ServerCallContext context) =>
        context.GetHttpContext().RequestServices.GetRequiredService<IEncryption>();

    private sealed class CryptoCallSession(IEncryption encryption)
    {
        private EncryptionDataModel? _envelope;
        private string? _aesKey;

        public T Decrypt<T>(T message) where T : class
        {
            if (!GrpcProtobufMapper.TryGetEnvelope(message, out var envelope))
                throw new RpcException(new Status(StatusCode.InvalidArgument, "Encrypted gRPC request must include encrypted_key and encrypted_data."));

            _envelope = envelope;
            var session = encryption.Decrypt<object>(envelope.EncryptedData, envelope.EncryptedKey);
            _aesKey = session.Key;
            return GrpcProtobufMapper.Parse<T>(ToJson(session.Value));
        }

        public T Encrypt<T>(T message) where T : class
        {
            if (_envelope is null || string.IsNullOrWhiteSpace(_aesKey))
                throw new RpcException(new Status(StatusCode.FailedPrecondition, "Encrypted gRPC response missing request crypto session."));

            var encryptedData = encryption.Encrypt(GrpcProtobufMapper.ToJson(message), _aesKey, null, _envelope.EncryptedData);
            var response = GrpcProtobufMapper.CreateMessage<T>();
            if (response is not IMessage protobuf)
                throw new RpcException(new Status(StatusCode.FailedPrecondition, $"{typeof(T).Name} must be a protobuf message with encrypted_data."));

            GrpcProtobufMapper.SetEnvelope(protobuf, encryptedData);
            return response;
        }

        private static string ToJson(object? value) => value switch
        {
            null => "{}",
            string text => text,
            JToken token => token.ToString(Formatting.None),
            _ => JsonConvert.SerializeObject(value)
        };
    }

    private sealed class DecryptingStreamReader<T>(IAsyncStreamReader<T> inner, CryptoCallSession session) : IAsyncStreamReader<T>
        where T : class
    {
        public T Current { get; private set; } = null!;

        public async Task<bool> MoveNext(CancellationToken cancellationToken)
        {
            if (!await inner.MoveNext(cancellationToken))
                return false;

            Current = session.Decrypt(inner.Current);
            return true;
        }
    }

    private sealed class EncryptingStreamWriter<T>(IServerStreamWriter<T> inner, CryptoCallSession session) : IServerStreamWriter<T>
        where T : class
    {
        public WriteOptions? WriteOptions
        {
            get => inner.WriteOptions;
            set => inner.WriteOptions = value;
        }

        public Task WriteAsync(T message) => inner.WriteAsync(session.Encrypt(message));
    }
}
