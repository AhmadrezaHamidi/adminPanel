using System.Diagnostics;
using Grpc.Core;
using Grpc.Core.Interceptors;
using Microsoft.Extensions.Logging;
using OmidBank.Common.Observability.CommonLogging;
using OmidBank.Common.Observability.Contracts;
using OmidBank.Common.Observability.Middlewares;

namespace OmidBank.Common.Observability.Grpc;

public sealed class GrpcLoggingInterceptor(ILogger<GrpcLoggingInterceptor> logger) : Interceptor
{
    public override async Task<TResponse> UnaryServerHandler<TRequest, TResponse>(
        TRequest request,
        ServerCallContext context,
        UnaryServerMethod<TRequest, TResponse> continuation)
        where TRequest : class
        where TResponse : class
    {
        var stopwatch = Stopwatch.StartNew();
        LogRequest(context, request);

        try
        {
            var response = await continuation(request, context);
            LogCompleted(context, stopwatch, response);
            return response;
        }
        catch (Exception ex)
        {
            LogFailure(context, ex);
            throw;
        }
    }

    public override async Task<TResponse> ClientStreamingServerHandler<TRequest, TResponse>(
        IAsyncStreamReader<TRequest> requestStream,
        ServerCallContext context,
        ClientStreamingServerMethod<TRequest, TResponse> continuation)
        where TRequest : class
        where TResponse : class
    {
        var stopwatch = Stopwatch.StartNew();
        CommonGrpcLog.GrpcInStreamStart(logger, context.Method);
        var tracked = new TrackingStreamReader<TRequest>(requestStream, message => LogRequest(context, message));

        try
        {
            var response = await continuation(tracked, context);
            stopwatch.Stop();
            CommonGrpcLog.GrpcInStreamEnd(logger, context.Method, (int)context.Status.StatusCode, stopwatch.ElapsedMilliseconds, tracked.Count);
            LogResponse(context, response);
            return response;
        }
        catch (Exception ex)
        {
            LogFailure(context, ex);
            throw;
        }
    }

    public override async Task ServerStreamingServerHandler<TRequest, TResponse>(
        TRequest request,
        IServerStreamWriter<TResponse> responseStream,
        ServerCallContext context,
        ServerStreamingServerMethod<TRequest, TResponse> continuation)
        where TRequest : class
        where TResponse : class
    {
        var stopwatch = Stopwatch.StartNew();
        CommonGrpcLog.GrpcInStreamStart(logger, context.Method);
        LogRequest(context, request);
        var tracked = new TrackingStreamWriter<TResponse>(responseStream, message => LogResponse(context, message));

        try
        {
            await continuation(request, tracked, context);
            stopwatch.Stop();
            CommonGrpcLog.GrpcInStreamEnd(logger, context.Method, (int)context.Status.StatusCode, stopwatch.ElapsedMilliseconds, tracked.Count);
        }
        catch (Exception ex)
        {
            LogFailure(context, ex);
            throw;
        }
    }

    public override async Task DuplexStreamingServerHandler<TRequest, TResponse>(
        IAsyncStreamReader<TRequest> requestStream,
        IServerStreamWriter<TResponse> responseStream,
        ServerCallContext context,
        DuplexStreamingServerMethod<TRequest, TResponse> continuation)
        where TRequest : class
        where TResponse : class
    {
        var stopwatch = Stopwatch.StartNew();
        CommonGrpcLog.GrpcInStreamStart(logger, context.Method);
        var trackedRequest = new TrackingStreamReader<TRequest>(requestStream, message => LogRequest(context, message));
        var trackedResponse = new TrackingStreamWriter<TResponse>(responseStream, message => LogResponse(context, message));

        try
        {
            await continuation(trackedRequest, trackedResponse, context);
            stopwatch.Stop();
            CommonGrpcLog.GrpcInStreamEnd(
                logger,
                context.Method,
                (int)context.Status.StatusCode,
                stopwatch.ElapsedMilliseconds,
                trackedRequest.Count + trackedResponse.Count);
        }
        catch (Exception ex)
        {
            LogFailure(context, ex);
            throw;
        }
    }

    private void LogRequest<TRequest>(ServerCallContext context, TRequest request) where TRequest : class
    {
        CommonGrpcLog.GrpcInRequestHeaders(logger, context.Method, ToSafeHeaders(context.RequestHeaders));
        CommonGrpcLog.GrpcInRequestBody(logger, context.Method, GrpcProtobufMapper.ToLogBody(request));
    }

    private void LogResponse<TResponse>(ServerCallContext context, TResponse response) where TResponse : class
    {
        var statusCode = (int)context.Status.StatusCode;
        CommonGrpcLog.GrpcInResponseHeaders(logger, context.Method, statusCode, ToSafeHeaders(context.ResponseTrailers));
        CommonGrpcLog.GrpcInResponseBody(logger, context.Method, statusCode, GrpcProtobufMapper.ToLogBody(response));
    }

    private void LogCompleted<TResponse>(ServerCallContext context, Stopwatch stopwatch, TResponse response)
        where TResponse : class
    {
        stopwatch.Stop();
        var statusCode = (int)context.Status.StatusCode;
        var tier = statusCode == 0 ? ELogTiers.Silver : ELogTiers.Gold;
        using var _ = logger.WithTier(tier);
        CommonGrpcLog.GrpcInUnary(logger, context.Method, statusCode, stopwatch.ElapsedMilliseconds);
        LogResponse(context, response);
    }

    private void LogFailure(ServerCallContext context, Exception exception)
    {
        switch (exception)
        {
            case RpcException { StatusCode: StatusCode.Cancelled }:
            case OperationCanceledException:
                CommonGrpcLog.GrpcInCancelled(logger, context.Method);
                break;
            case RpcException { StatusCode: StatusCode.DeadlineExceeded }:
                CommonGrpcLog.GrpcInDeadlineExceeded(logger, context.Method);
                break;
            default:
                using (logger.Gold())
                    CommonGrpcLog.GrpcInFailure(logger, context.Method, exception);
                break;
        }
    }

    private static Dictionary<string, string[]> ToSafeHeaders(Metadata metadata) =>
        MiddlewareUtility.GetSafeHeaders(
            metadata.Select(entry => new KeyValuePair<string, IEnumerable<string>>(entry.Key, [entry.Value])));

    private sealed class TrackingStreamReader<T>(IAsyncStreamReader<T> inner, Action<T> onMessage) : IAsyncStreamReader<T>
        where T : class
    {
        public int Count { get; private set; }
        public T Current => inner.Current;

        public async Task<bool> MoveNext(CancellationToken cancellationToken)
        {
            var moved = await inner.MoveNext(cancellationToken);
            if (!moved)
                return false;

            Count++;
            onMessage(inner.Current);
            return true;
        }
    }

    private sealed class TrackingStreamWriter<T>(IServerStreamWriter<T> inner, Action<T> onMessage) : IServerStreamWriter<T>
        where T : class
    {
        public int Count { get; private set; }

        public WriteOptions? WriteOptions
        {
            get => inner.WriteOptions;
            set => inner.WriteOptions = value;
        }

        public Task WriteAsync(T message)
        {
            Count++;
            onMessage(message);
            return inner.WriteAsync(message);
        }
    }
}
