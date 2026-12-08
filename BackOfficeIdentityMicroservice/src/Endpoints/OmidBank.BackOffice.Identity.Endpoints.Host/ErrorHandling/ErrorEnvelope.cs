using System.Text;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using Newtonsoft.Json;
using OmidBank.AdminPanel.Resource.Globals.Errors;
using OmidBank.Common.Models.Read.Results;

namespace OmidBank.AdminPanel.Endpoints.Host.ErrorHandling;

/// <summary>
/// 404 (no such route), 405 (wrong method), 429 (rate limit) and an unhandled exception (500) answer with the same
/// <see cref="Result{T}"/> envelope as every other AdminPanel error, instead of an empty body. A 500 never carries the
/// exception's message or stack trace: the exception handler middleware logs it.
/// </summary>
public static class ErrorEnvelope
{
    public static WebApplication UseErrorEnvelope(this WebApplication app)
    {
        app.UseExceptionHandler(new ExceptionHandlerOptions
        {
            ExceptionHandler = context =>
                WriteAsync(context, StatusCodes.Status500InternalServerError, EErrorCategory.Internal,
                    AdminPanelErrorCodes.InternalError, AdminPanelErrorMessages.InternalError),
            // Without this the handler's own 404 would be rethrown as the original exception.
            StatusCodeSelector = _ => StatusCodes.Status500InternalServerError
        });

        // Runs only for a response with no body yet, so a controller's own NotFound(result) is left as it is.
        app.UseStatusCodePages(context =>
        {
            var http = context.HttpContext;
            return http.Response.StatusCode switch
            {
                StatusCodes.Status404NotFound => WriteAsync(http, StatusCodes.Status404NotFound, EErrorCategory.NotFound,
                    AdminPanelErrorCodes.RouteNotFound, AdminPanelErrorMessages.RouteNotFound),
                StatusCodes.Status405MethodNotAllowed => WriteAsync(http, StatusCodes.Status405MethodNotAllowed,
                    EErrorCategory.Validation, AdminPanelErrorCodes.MethodNotAllowed, AdminPanelErrorMessages.MethodNotAllowed),
                StatusCodes.Status429TooManyRequests => WriteAsync(http, StatusCodes.Status429TooManyRequests,
                    EErrorCategory.Business, AdminPanelErrorCodes.TooManyRequests, AdminPanelErrorMessages.TooManyRequests),
                _ => Task.CompletedTask
            };
        });

        return app;
    }

    /// <summary>Serialized with the controllers' own Newtonsoft settings, so the shape matches their responses.</summary>
    private static Task WriteAsync(HttpContext context, int status, EErrorCategory category, string code, string message)
    {
        var settings = context.RequestServices.GetRequiredService<IOptions<MvcNewtonsoftJsonOptions>>().Value.SerializerSettings;
        var body = JsonConvert.SerializeObject(Result<object>.Failure(category, code, message), settings);

        context.Response.StatusCode = status;
        context.Response.ContentType = "application/json; charset=utf-8";
        return context.Response.WriteAsync(body, Encoding.UTF8);
    }
}
