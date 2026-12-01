// نسخهٔ اصلی از بستهٔ OmidBank.Common 0.0.14-order.1 (AdminPanelMicroservice/nupkgs قبلی) برگردانده شد.

using System.Data.SqlClient;
using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using System.Text;
using FluentValidation;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json;
using Newtonsoft.Json.Serialization;
using OmidBank.Common.Exceptions;
using OmidBank.Common.Models.Read.Results;
using OmidBank.Common.Observability.CommonLogging;
using OmidBank.Common.Observability.Contracts;

namespace OmidBank.Common.Observability.Middlewares;

public sealed class RequestSummaryMiddleware(RequestDelegate next, ILogger<RequestSummaryMiddleware> logger, IHostEnvironment env)
{
    private static readonly JsonSerializerSettings ResponseSettings = new()
    {
        ContractResolver = new CamelCasePropertyNamesContractResolver()
    };

    public async Task Invoke(HttpContext context)
    {
        if (context.WebSockets.IsWebSocketRequest || MiddlewareUtility.IsGrpc(context))
        {
            await next(context);
            return;
        }

        await InvokeHttp(context);
    }

    private async Task InvokeHttp(HttpContext context)
    {
        var stopwatch = Stopwatch.StartNew();
        var requestBody = await MiddlewareUtility.ReadStructuredRequestBody(context);
        var bufferResponse = MiddlewareUtility.ShouldBufferResponse(context);
        var originalResponseBody = context.Response.Body;
        MemoryStream? responseBodyBuffer = null;
        if (bufferResponse)
        {
            responseBodyBuffer = new MemoryStream();
            context.Response.Body = responseBodyBuffer;
        }

        object? responseBody = null;
        try
        {
            try
            {
                using (logger.Silver())
                    await next(context);
            }
            catch (Exception ex)
            {
                await HandleException(context, ex);
            }
            finally
            {
                if (bufferResponse)
                    responseBody = await MiddlewareUtility.ReadStructuredResponseBody(context);

                LogHttp(context, stopwatch, requestBody, responseBody);
            }

            if (responseBodyBuffer is not null)
            {
                responseBodyBuffer.Position = 0;
                await responseBodyBuffer.CopyToAsync(originalResponseBody);
            }
        }
        finally
        {
            context.Response.Body = originalResponseBody;
            if (responseBodyBuffer is not null)
                await responseBodyBuffer.DisposeAsync();
        }
    }

    private async Task HandleException(HttpContext context, Exception ex)
    {
        var (statusCode, category, code) = MapToHttp(ex);
        using (logger.Gold())
            CommonHttpLog.HttpInFailure(logger, context.Request.Method, context.Request.Host.Value!, context.Request.Path, code, (int)statusCode, ex);

        if (context.Response.HasStarted)
            return;

        var result = Result<object>.Failure(category, code, env.IsDevelopment() ? ex.ToString() : "");
        context.Response.Clear();
        context.Response.ContentType = "application/problem+json";
        context.Response.StatusCode = (int)statusCode;
        await context.Response.WriteAsync(JsonConvert.SerializeObject(result, ResponseSettings), Encoding.UTF8);
    }

    private void LogHttp(HttpContext context, Stopwatch stopwatch, object? requestBody, object? responseBody)
    {
        stopwatch.Stop();
        var logTier = context.Response.StatusCode < 500 ? ELogTiers.Silver : ELogTiers.Gold;
        using (logger.WithTier(logTier))
        {
            var method = context.Request.Method;
            string path = context.Request.Path;
            CommonHttpLog.HttpInSummary(logger, method, path, context.Response.StatusCode, stopwatch.ElapsedMilliseconds);
            CommonHttpLog.HttpInRequestHeaders(logger, method, path, MiddlewareUtility.GetSafeHeaders(context.Request.Headers));
            if (requestBody is not null)
                CommonHttpLog.HttpInRequestBody(logger, method, path, requestBody);

            CommonHttpLog.HttpInResponseHeaders(logger, method, path, context.Response.StatusCode, MiddlewareUtility.GetSafeHeaders(context.Response.Headers));
            if (responseBody is not null)
                CommonHttpLog.HttpInResponseBody(logger, method, path, context.Response.StatusCode, responseBody);
        }
    }

    private static (HttpStatusCode StatusCode, EErrorCategory Category, string Code) MapToHttp(Exception ex) => ex switch
    {
        ValidationException => (HttpStatusCode.BadRequest, EErrorCategory.Validation, "validation-error"),
        NonRecoverableException => (HttpStatusCode.UnprocessableEntity, EErrorCategory.Internal, "non-recoverable"),
        RecoverableException => (HttpStatusCode.ServiceUnavailable, EErrorCategory.Internal, "recoverable"),
        DomainRuleViolationException => (HttpStatusCode.Conflict, EErrorCategory.Internal, "domain-rule-violation"),
        TimeoutException => (HttpStatusCode.RequestTimeout, EErrorCategory.Internal, "TimeOut"),
        SocketException => (HttpStatusCode.InternalServerError, EErrorCategory.Internal, "NotConnectToServerTryAgain"),
        SqlException sql => sql.Number switch
        {
            2601 => (HttpStatusCode.InternalServerError, EErrorCategory.Internal, "TheTransactionIsADuplicate"),
            547 => (HttpStatusCode.InternalServerError, EErrorCategory.Internal, "ForeignKeyViolation"),
            2627 => (HttpStatusCode.InternalServerError, EErrorCategory.Internal, "DuplicateKey"),
            _ => (HttpStatusCode.InternalServerError, EErrorCategory.Internal, "SqlException")
        },
        UnauthorizedAccessException => (HttpStatusCode.Unauthorized, EErrorCategory.Internal, "Unauthorized"),
        ArgumentException => (HttpStatusCode.BadRequest, EErrorCategory.Internal, "BadRequest"),
        InvalidOperationException => (HttpStatusCode.BadRequest, EErrorCategory.Internal, "InvalidOperation"),
        KeyNotFoundException => (HttpStatusCode.NotFound, EErrorCategory.Internal, "ItemIsNotFound"),
        _ => (HttpStatusCode.InternalServerError, EErrorCategory.Internal, "unexpected")
    };
}
