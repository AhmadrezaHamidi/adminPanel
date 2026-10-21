using System.Text.Json;
using FacilityManagement.Application.Handler.Shared;
using Microsoft.AspNetCore.Diagnostics;
using static OmidBank.Common.Enums;

namespace Admin.Api.Middlewares;

/// <summary>
/// همهٔ خطاهای API پنل Facility با یک قالب برمی‌گردند (همان BaseMessageResponse: isSuccess، statusCode، message، data):
/// - خطای اعتبارسنجی ورودی (ModelState) ← 400 با پیام فارسی و فهرست فیلدها (به‌جای ProblemDetails انگلیسی)
/// - Identity در دسترس نیست ← 503
/// - خطای پیش‌بینی‌نشده ← 500 با پیام عمومی فارسی؛ جزئیات فقط در لاگ (و در محیط توسعه در فیلد detail)
/// Program.cs:  builder.Services.AddFacilityErrorHandling();  و  app.UseFacilityErrorHandling();
/// </summary>
public static class FacilityErrorHandling
{
    public const string InvalidInputMessage = "اطلاعات ورودی معتبر نیست.";
    public const string UnexpectedMessage = "خطای پیش‌بینی‌نشده‌ای رخ داد؛ دوباره تلاش کنید و اگر تکرار شد به پشتیبانی اطلاع دهید.";
    public const string IdentityUnavailableMessage = "سرویس احراز هویت در دسترس نیست؛ چند لحظه بعد دوباره تلاش کنید.";

    private static readonly JsonSerializerOptions Json = new JsonSerializerOptions(JsonSerializerDefaults.Web);

    public static IServiceCollection AddFacilityErrorHandling(this IServiceCollection services)
    {
        services.Configure<ApiBehaviorOptions>(options =>
        {
            options.InvalidModelStateResponseFactory = context =>
            {
                var errors = context.ModelState
                    .Where(e => e.Value != null && e.Value.Errors.Count > 0)
                    .ToDictionary(
                        e => JsonNamingPolicy.CamelCase.ConvertName(e.Key.TrimStart('$', '.')),
                        e => e.Value!.Errors.Select(x => Translate(x.ErrorMessage)).Distinct().ToArray());
                var first = errors.Values.SelectMany(x => x).FirstOrDefault();
                var message = first is null ? InvalidInputMessage : $"{InvalidInputMessage} {first}";
                return new BadRequestObjectResult(new
                {
                    isSuccess = false,
                    statusCode = EResponseStatusCode.WrongParameters,
                    message,
                    data = (object?)null,
                    errors,
                });
            };
        });
        return services;
    }

    public static IApplicationBuilder UseFacilityErrorHandling(this IApplicationBuilder app)
    {
        var env = app.ApplicationServices.GetRequiredService<IWebHostEnvironment>();
        return app.UseExceptionHandler(builder => builder.Run(async context =>
        {
            var error = context.Features.Get<IExceptionHandlerFeature>()?.Error;
            var logger = context.RequestServices.GetRequiredService<ILoggerFactory>().CreateLogger("FacilityPanel");
            logger.LogError(error, "Unhandled exception on {Method} {Path}", context.Request.Method, context.Request.Path);

            int status;
            string message;
            if (error is BadHttpRequestException bad && bad.StatusCode == StatusCodes.Status413PayloadTooLarge)
            {
                status = StatusCodes.Status413PayloadTooLarge;
                message = "حجم فایل یا درخواست بیش از حد مجاز است.";
            }
            else if (error is BadHttpRequestException)
            {
                status = StatusCodes.Status400BadRequest;
                message = InvalidInputMessage;
            }
            else if (error is HttpRequestException)
            {
                status = StatusCodes.Status503ServiceUnavailable;
                message = IdentityUnavailableMessage;
            }
            else if (error is OperationCanceledException)
            {
                status = 499;
                message = "درخواست لغو شد.";
            }
            else
            {
                status = StatusCodes.Status500InternalServerError;
                message = UnexpectedMessage;
            }

            context.Response.StatusCode = status;
            context.Response.ContentType = "application/json; charset=utf-8";
            var code = status == StatusCodes.Status400BadRequest ? EResponseStatusCode.WrongParameters : EResponseStatusCode.InternalServerError;
            object body = env.IsDevelopment()
                ? new { isSuccess = false, statusCode = code, message, data = (object?)null, detail = error?.Message }
                : new { isSuccess = false, statusCode = code, message, data = (object?)null };
            await context.Response.WriteAsync(JsonSerializer.Serialize(body, Json));
        }));
    }

    /// <summary>پیام‌های پیش‌فرض انگلیسی ASP.NET برای ورودی‌های رایج.</summary>
    private static string Translate(string message)
    {
        if (string.IsNullOrWhiteSpace(message)) return "مقدار نامعتبر است.";
        if (message.Contains("is required", StringComparison.OrdinalIgnoreCase)) return "این فیلد الزامی است.";
        if (message.Contains("could not be converted", StringComparison.OrdinalIgnoreCase)
            || message.Contains("is not valid", StringComparison.OrdinalIgnoreCase)
            || message.Contains("JSON", StringComparison.Ordinal))
            return "قالب مقدار واردشده درست نیست.";
        if (message.Contains("maximum length", StringComparison.OrdinalIgnoreCase)) return "طول مقدار بیش از حد مجاز است.";
        if (message.Contains("minimum length", StringComparison.OrdinalIgnoreCase)) return "طول مقدار کمتر از حد مجاز است.";
        if (message.Contains("must be between", StringComparison.OrdinalIgnoreCase)) return "مقدار خارج از بازهٔ مجاز است.";
        return message;   // پیام‌های فارسی که خود قراردادها تعریف کرده‌اند بدون تغییر برمی‌گردند
    }
}
