namespace FacilityManagement.Domain.Exceptions;

/// <summary>
/// نقض قاعدهٔ کسب‌وکار. پیام فارسی مستقیم به کاربر نشان داده می‌شود.
/// StatusCode کد HTTP است (۴۰۰، ۴۰۳، ۴۰۴، ۴۰۹)؛ FacilityExceptionBehavior آن را به EResponseStatusCode پاسخ تبدیل می‌کند.
/// </summary>
public class FacilityDomainException : Exception
{
    public FacilityDomainException(string message, int statusCode = 400) : base(message)
    {
        StatusCode = statusCode;
    }

    public int StatusCode { get; }

    public static FacilityDomainException NotFound(string message) => new FacilityDomainException(message, 404);

    public static FacilityDomainException Forbidden(string message = "به این مورد دسترسی ندارید.") => new FacilityDomainException(message, 403);

    public static FacilityDomainException Conflict(string message = "این رکورد هم‌زمان توسط کاربر دیگری تغییر کرده است؛ صفحه را دوباره بارگذاری کنید.") =>
        new FacilityDomainException(message, 409);
}
