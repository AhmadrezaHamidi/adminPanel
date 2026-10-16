using IdentityService.Domain.Authorization;
using OmidBank.Common.Base.Shared;
using static OmidBank.Common.Enums;

namespace IdentityService.Application.Common;

/// <summary>
/// ساخت پاسخ‌های استاندارد ماژول مدیریت کاربران با MessageResponse پروژه.
/// ⚠ کدهای EResponseStatusCode را با enum واقعی تطبیق بده. اگر Conflict یا Forbidden جدا دارید،
///   Conflict و Forbidden را به آن‌ها وصل کن (الان BadRequest + پیام است تا فرانت با 401 بیرون نیندازد).
/// </summary>
public static class UserManagementResult
{
    public static BaseMessageResponse<T> Ok<T>(T data) =>
        MessageResponse.GenerateMessageResponse(EResponseStatusCode.DoneSuccessfully, data);

    public static BaseMessageResponse<T> NotFound<T>(string message = "مورد یافت نشد.") =>
        With<T>(EResponseStatusCode.ItemIsNotFound, message);

    public static BaseMessageResponse<T> Invalid<T>(string message) =>
        With<T>(EResponseStatusCode.BadRequest, message);

    /// <summary>تکراری یا تغییر هم‌زمان (RowVersion).</summary>
    public static BaseMessageResponse<T> Conflict<T>(string message) =>
        With<T>(EResponseStatusCode.BadRequest, message);

    /// <summary>قاعدهٔ امنیتی (ارتقای غیرمجاز، آخرین ادمین، ...).</summary>
    public static BaseMessageResponse<T> Forbidden<T>(string message) =>
        With<T>(EResponseStatusCode.BadRequest, message);

    public static BaseMessageResponse<T> FromDomain<T>(IdentityDomainException ex) => Invalid<T>(ex.Message);

    public const string ConcurrencyMessage = "این رکورد هم‌زمان توسط کاربر دیگری تغییر کرده است؛ صفحه را دوباره بارگذاری کنید.";

    private static BaseMessageResponse<T> With<T>(EResponseStatusCode code, string message)
    {
        var response = MessageResponse.GenerateMessageResponse<T>(code);
        response.Message = message;
        return response;
    }
}
