using System.Text.Json;

namespace FacilityService.Application.Handler.ChangeLogs.Shared;

/// <summary>یک تنظیم JSON برای مقدارهای قبلی/جدید گزارش تغییرات (هم Handlerهای قدیمی، هم Handlerهای رویداد).</summary>
public static class ChangeLogJson
{
    public static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web)
    {
        Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    public static string? ToJson(object? value) => value == null ? null : JsonSerializer.Serialize(value, Options);
}
