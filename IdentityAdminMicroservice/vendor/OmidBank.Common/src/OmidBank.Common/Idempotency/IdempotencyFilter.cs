using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using Newtonsoft.Json;
using Newtonsoft.Json.Serialization;
using OmidBank.Common.Controllers;
using OmidBank.Common.Models.Read.Results;

namespace OmidBank.Common.Idempotency;

/// <summary>
/// Applies <see cref="IdempotentAttribute"/>. Runs only when the caller sends an <c>Idempotency-Key</c> header,
/// so existing clients keep working unchanged.
///
/// With a key: the first request runs and its 2xx response is stored; a repeat with the same key and the same
/// content gets that stored response back without running the action again; a repeat while the first is still
/// running is answered 409; the same key with different content is answered 422. A response that is not 2xx
/// releases the key, so the caller can fix the request and send it again under the same key.
/// </summary>
public sealed class IdempotencyFilter(IIdempotencyGuard guard) : IAsyncActionFilter
{
    public const string ReplayedHeader = "Idempotent-Replayed";

    // Same casing the MVC Newtonsoft formatter writes, so a replayed body is byte-for-byte what the client saw.
    private static readonly JsonSerializerSettings WireSettings = new()
    {
        ContractResolver = new CamelCasePropertyNamesContractResolver()
    };

    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        var key = ReadKey(context.HttpContext.Request);
        if (key is null)
        {
            await next();
            return;
        }

        if (key.Length > IdempotencyOptions.MaxKeyLength)
        {
            context.Result = Failure(
                StatusCodes.Status400BadRequest,
                EErrorCategory.Validation,
                "Idempotency-KeyInvalid",
                $"The {IdempotencyOptions.HeaderName} header is longer than {IdempotencyOptions.MaxKeyLength} characters.");
            return;
        }

        var scope = ScopeOf(context);
        // Taken before the action runs: actions may fill route values into the argument afterwards.
        var fingerprint = IdempotencyGuard.Fingerprint(PayloadOf(context));
        var begin = await guard.BeginAsync(scope, key, fingerprint);
        switch (begin.State)
        {
            case EIdempotencyState.Replay:
                context.HttpContext.Response.Headers[ReplayedHeader] = "true";
                context.Result = Replay(begin.Entry!);
                return;
            case EIdempotencyState.InProgress:
                context.Result = Failure(
                    StatusCodes.Status409Conflict,
                    EErrorCategory.Business,
                    IdempotencyGuard.InProgressCode,
                    "A request with this idempotency key is still being processed. Retry shortly.");
                return;
            case EIdempotencyState.Conflict:
                context.Result = Failure(
                    StatusCodes.Status422UnprocessableEntity,
                    EErrorCategory.Validation,
                    IdempotencyGuard.KeyReusedCode,
                    "This idempotency key was already used with a different request.");
                return;
        }

        var executed = await next();
        if (executed.Exception is not null && !executed.ExceptionHandled)
        {
            await guard.AbandonAsync(scope, key);
            return;
        }

        if (!TryCapture(executed.Result, context.HttpContext.Response, out var stored))
        {
            await guard.AbandonAsync(scope, key);
            return;
        }

        await guard.CompleteAsync(scope, key, stored with { Fingerprint = fingerprint });
    }

    private static string? ReadKey(HttpRequest request)
    {
        if (!request.Headers.TryGetValue(IdempotencyOptions.HeaderName, out var values))
            return null;

        var key = values.ToString().Trim();
        return key.Length == 0 ? null : key;
    }

    /// <summary>The route plus the caller: two users may legitimately choose the same key.</summary>
    private static string ScopeOf(ActionExecutingContext context)
    {
        var request = context.HttpContext.Request;
        var user = (context.Controller as BaseController)?.BaseRequest.CurrentUser;
        var caller = user is null
            ? IdempotencyGuard.Fingerprint(request.Headers["Authorization"].ToString())
            : user.NationalCode;

        return $"{request.Method}:{request.Path.Value?.ToLowerInvariant()}:{caller}";
    }

    private static string PayloadOf(ActionExecutingContext context)
    {
        var arguments = context.ActionArguments
            .Where(pair => pair.Value is not CancellationToken)
            .OrderBy(pair => pair.Key, StringComparer.Ordinal)
            .ToDictionary(pair => pair.Key, pair => pair.Value);

        return JsonConvert.SerializeObject(arguments, WireSettings);
    }

    private static bool TryCapture(IActionResult? result, HttpResponse response, out IdempotencyEntry stored)
    {
        stored = new IdempotencyEntry();

        if (result is ObjectResult objectResult)
        {
            var status = objectResult.StatusCode ?? StatusCodes.Status200OK;
            if (status is < 200 or >= 300)
                return false;

            stored = new IdempotencyEntry
            {
                StatusCode = status,
                ContentType = "application/json",
                Body = JsonConvert.SerializeObject(objectResult.Value, WireSettings)
            };
            return true;
        }

        if (result is IStatusCodeActionResult { StatusCode: >= 200 and < 300 } statusResult)
        {
            stored = new IdempotencyEntry { StatusCode = statusResult.StatusCode!.Value };
            return true;
        }

        return false;
    }

    private static IActionResult Replay(IdempotencyEntry entry) =>
        entry.Body is null
            ? new StatusCodeResult(entry.StatusCode)
            : new ContentResult
            {
                StatusCode = entry.StatusCode,
                ContentType = entry.ContentType,
                Content = entry.Body
            };

    private static IActionResult Failure(int status, EErrorCategory category, string code, string message) =>
        new ContentResult
        {
            StatusCode = status,
            ContentType = "application/json",
            Content = JsonConvert.SerializeObject(Result<object>.Failure(category, code, message), WireSettings)
        };
}
