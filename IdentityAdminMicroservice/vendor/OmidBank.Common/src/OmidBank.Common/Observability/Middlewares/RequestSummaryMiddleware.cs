#nullable enable
using System.Data.SqlClient;
using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using System.Text;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json;
using Newtonsoft.Json.Serialization;
using OmidBank.Common.Exceptions;
using OmidBank.Common.Models.Read.Results;
using OmidBank.Common.Observability.CommonLogging;
using OmidBank.Common.Observability.Contracts;
using ValidationException = FluentValidation.ValidationException;

namespace OmidBank.Common.Observability.Middlewares;

public sealed class RequestSummaryMiddleware(
    RequestDelegate next,
    ILogger<RequestSummaryMiddleware> logger,
    IHostEnvironment env)
{
    // Same casing the MVC Newtonsoft formatter uses, so an error body looks like any other response.
    private static readonly JsonSerializerSettings ResponseSettings = new()
    {
        ContractResolver = new CamelCasePropertyNamesContractResolver()
    };

    public async Task Invoke(HttpContext context)
    {
        if (context.WebSockets.IsWebSocketRequest)
            await next(context);
        else if (MiddlewareUtility.IsGrpc(context))
            await next(context);
        else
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
        var (statusCode, errorCategory, errorCode) = MapToHttp(ex);
        using (logger.Gold())
            CommonHttpLog.HttpInFailure(logger, context.Request.Method, context.Request.Host.Value, context.Request.Path, errorCode, (int)statusCode, ex);

        if (!context.Response.HasStarted)
        {
            var baseMessage = Result<object>.Failure(errorCategory, errorCode, env.IsDevelopment() ? ex.ToString() : "");

            context.Response.Clear();
            context.Response.ContentType = "application/problem+json";
            context.Response.StatusCode = (int)statusCode;
            await context.Response.WriteAsync(JsonConvert.SerializeObject(baseMessage, ResponseSettings), Encoding.UTF8);
        }
    }

    private void LogHttp(HttpContext context, Stopwatch stopwatch, object? requestBody, object? responseBody)
    {
        stopwatch.Stop();
        var tier = context.Response.StatusCode >= 500 ? ELogTiers.Gold : ELogTiers.Silver;
        using var _ = logger.WithTier(tier);
        CommonHttpLog.HttpInSummary(logger, context.Request.Method, context.Request.Path, context.Response.StatusCode, stopwatch.ElapsedMilliseconds);

        CommonHttpLog.HttpInRequestHeaders(logger, context.Request.Method, context.Request.Path, MiddlewareUtility.GetSafeHeaders(context.Request.Headers));
        if (requestBody is not null)
            CommonHttpLog.HttpInRequestBody(logger, context.Request.Method, context.Request.Path, requestBody);

        CommonHttpLog.HttpInResponseHeaders(logger, context.Request.Method, context.Request.Path, context.Response.StatusCode, MiddlewareUtility.GetSafeHeaders(context.Response.Headers));
        if (responseBody is not null)
            CommonHttpLog.HttpInResponseBody(logger, context.Request.Method, context.Request.Path, context.Response.StatusCode, responseBody);
    }

    private static (HttpStatusCode statusCode, EErrorCategory errorCategory, string errorCode) MapToHttp(Exception ex) =>
        ex switch
        {
            ValidationException => (HttpStatusCode.BadRequest, EErrorCategory.Validation, "validation-error"),
            NonRecoverableException => (HttpStatusCode.UnprocessableContent, EErrorCategory.Internal, "non-recoverable"),
            RecoverableException => (HttpStatusCode.ServiceUnavailable, EErrorCategory.Internal, "recoverable"),
            DomainRuleViolationException => (HttpStatusCode.Conflict, EErrorCategory.Internal, "domain-rule-violation"),
            TimeoutException => (HttpStatusCode.RequestTimeout, EErrorCategory.Internal, "TimeOut"),
            SocketException => (HttpStatusCode.InternalServerError, EErrorCategory.Internal, "NotConnectToServerTryAgain"),
            SqlException { Number: 2601 } => (HttpStatusCode.InternalServerError, EErrorCategory.Internal, "TheTransactionIsADuplicate"),
            SqlException { Number: 547 } => (HttpStatusCode.InternalServerError, EErrorCategory.Internal, "ForeignKeyViolation"),
            SqlException { Number: 2627 } => (HttpStatusCode.InternalServerError, EErrorCategory.Internal, "DuplicateKey"),
            SqlException => (HttpStatusCode.InternalServerError, EErrorCategory.Internal, "SqlException"),
            UnauthorizedAccessException => (HttpStatusCode.Unauthorized, EErrorCategory.Internal, "Unauthorized"),
            ArgumentNullException => (HttpStatusCode.BadRequest, EErrorCategory.Internal, "BadRequest"),
            ArgumentException => (HttpStatusCode.BadRequest, EErrorCategory.Internal, "BadRequest"),
            InvalidOperationException => (HttpStatusCode.BadRequest, EErrorCategory.Internal, "InvalidOperation"),
            KeyNotFoundException => (HttpStatusCode.NotFound, EErrorCategory.Internal, "ItemIsNotFound"),
            _ => (HttpStatusCode.InternalServerError, EErrorCategory.Internal, "unexpected")
        };
}
