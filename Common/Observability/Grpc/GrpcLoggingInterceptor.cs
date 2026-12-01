// این فایل در کدهای ارسالی نبود؛ از OmidBank.Common 0.0.14-order.1 (AdminPanelMicroservice/nupkgs) بازنویسی شد تا پروژه Build شود.
using System.Diagnostics;
using Grpc.Core;
using Grpc.Core.Interceptors;
using Microsoft.Extensions.Logging;

namespace OmidBank.Common.Observability.Grpc;

/// <summary>
/// لاگ ساده‌شدهٔ فراخوانی‌های gRPC. نسخهٔ اصلی (CommonGrpcLog و LogTiers) در کدهای ارسالی نبود؛
/// فایل واقعی خودتان را جایگزین این کنید.
/// </summary>
public sealed class GrpcLoggingInterceptor(ILogger<GrpcLoggingInterceptor> logger) : Interceptor
{
    public override async Task<TResponse> UnaryServerHandler<TRequest, TResponse>(
        TRequest request, ServerCallContext context, UnaryServerMethod<TRequest, TResponse> continuation)
    {
        var stopwatch = Stopwatch.StartNew();
        try
        {
            var response = await continuation(request, context);
            logger.LogInformation("gRPC in {Method} status={Status} elapsed={ElapsedMs}ms",
                context.Method, context.Status.StatusCode, stopwatch.ElapsedMilliseconds);
            return response;
        }
        catch (Exception exception)
        {
            LogFailure(context, exception);
            throw;
        }
    }

    public override async Task<TResponse> ClientStreamingServerHandler<TRequest, TResponse>(
        IAsyncStreamReader<TRequest> requestStream, ServerCallContext context, ClientStreamingServerMethod<TRequest, TResponse> continuation)
    {
        try
        {
            return await continuation(requestStream, context);
        }
        catch (Exception exception)
        {
            LogFailure(context, exception);
            throw;
        }
    }

    public override async Task ServerStreamingServerHandler<TRequest, TResponse>(
        TRequest request, IServerStreamWriter<TResponse> responseStream, ServerCallContext context, ServerStreamingServerMethod<TRequest, TResponse> continuation)
    {
        try
        {
            await continuation(request, responseStream, context);
        }
        catch (Exception exception)
        {
            LogFailure(context, exception);
            throw;
        }
    }

    public override async Task DuplexStreamingServerHandler<TRequest, TResponse>(
        IAsyncStreamReader<TRequest> requestStream, IServerStreamWriter<TResponse> responseStream, ServerCallContext context,
        DuplexStreamingServerMethod<TRequest, TResponse> continuation)
    {
        try
        {
            await continuation(requestStream, responseStream, context);
        }
        catch (Exception exception)
        {
            LogFailure(context, exception);
            throw;
        }
    }

    private void LogFailure(ServerCallContext context, Exception exception)
    {
        switch (exception)
        {
            case RpcException { StatusCode: StatusCode.Cancelled }:
            case OperationCanceledException:
                logger.LogInformation("gRPC in {Method} cancelled", context.Method);
                break;
            case RpcException { StatusCode: StatusCode.DeadlineExceeded }:
                logger.LogWarning("gRPC in {Method} deadline exceeded", context.Method);
                break;
            default:
                logger.LogError(exception, "gRPC in {Method} failed", context.Method);
                break;
        }
    }
}
