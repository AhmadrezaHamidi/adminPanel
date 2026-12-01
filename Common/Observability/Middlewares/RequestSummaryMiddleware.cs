// این فایل در کدهای ارسالی نبود؛ از OmidBank.Common 0.0.14-order.1 (AdminPanelMicroservice/nupkgs) بازنویسی شد تا پروژه Build شود.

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

namespace OmidBank.Common.Observability.Middlewares;

/// <summary>
/// لاگ خلاصهٔ هر درخواست HTTP و تبدیل exceptionها به Result با status مناسب (همان نگاشت بستهٔ 0.0.14-order.1).
/// بدنهٔ درخواست و پاسخ فقط در سطح Debug لاگ می‌شود تا رمز عبور و OTP در لاگ عادی نیاید.
/// </summary>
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
        var logBodies = logger.IsEnabled(LogLevel.Debug);
        var requestBody = logBodies && MiddlewareUtility.CanReadBody(context.Request)
            ? await MiddlewareUtility.ReadRequestBodyAsync(context.Request, context.RequestAborted)
            : null;

        var bufferResponse = logBodies && MiddlewareUtility.ShouldBufferResponse(context);
        var originalResponseBody = context.Response.Body;
        MemoryStream? responseBuffer = null;
        if (bufferResponse)
        {
            responseBuffer = new MemoryStream();
            context.Response.Body = responseBuffer;
        }

        try
        {
            string? responseBody = null;
            try
            {
                await next(context);
            }
            catch (Exception ex)
            {
                await HandleException(context, ex);
            }
            finally
            {
                if (responseBuffer is not null)
                    responseBody = await MiddlewareUtility.ReadResponseBodyAsync(context.Response);

                LogHttp(context, stopwatch, requestBody, responseBody);
            }

            if (responseBuffer is not null)
            {
                responseBuffer.Position = 0;
                await responseBuffer.CopyToAsync(originalResponseBody);
            }
        }
        finally
        {
            context.Response.Body = originalResponseBody;
            if (responseBuffer is not null)
                await responseBuffer.DisposeAsync();
        }
    }

    private async Task HandleException(HttpContext context, Exception ex)
    {
        var (statusCode, category, code) = MapToHttp(ex);
        logger.LogError(ex, "HTTP in {Method} {Host}{Path} failed: {ErrorCode} status={Status}",
            context.Request.Method, context.Request.Host.Value, context.Request.Path, code, (int)statusCode);

        if (context.Response.HasStarted)
            return;

        var result = Result<object>.Failure(category, code, env.IsDevelopment() ? ex.ToString() : "");
        context.Response.Clear();
        context.Response.ContentType = "application/problem+json";
        context.Response.StatusCode = (int)statusCode;
        await context.Response.WriteAsync(JsonConvert.SerializeObject(result, ResponseSettings), Encoding.UTF8);
    }

    private void LogHttp(HttpContext context, Stopwatch stopwatch, string? requestBody, string? responseBody)
    {
        stopwatch.Stop();
        var level = context.Response.StatusCode < 500 ? LogLevel.Information : LogLevel.Error;
        logger.Log(level, "HTTP in {Method} {Path} status={Status} elapsed={ElapsedMs}ms",
            context.Request.Method, context.Request.Path, context.Response.StatusCode, stopwatch.ElapsedMilliseconds);

        if (requestBody is not null)
            logger.LogDebug("HTTP in {Method} {Path} request body {Body}", context.Request.Method, context.Request.Path, requestBody);
        if (responseBody is not null)
            logger.LogDebug("HTTP in {Method} {Path} response body {Body}", context.Request.Method, context.Request.Path, responseBody);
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
