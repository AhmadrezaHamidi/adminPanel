using static OmidBank.Common.Enums;

namespace FacilityManagement.Application.Handler.Shared;

/// <summary>
/// نگاشت یکسان کد HTTP ↔ EResponseStatusCode ِ OmidBank.Common برای پاسخ‌های Facility.
/// فرانت از کد HTTP تصمیم می‌گیرد (۴۰۱ ← ورود، ۴۰۳ ← بدون دسترسی، ۴۰۴ ← خارج از دامنه، ۴۲۲ ← فایل پرسنل رد شد)،
/// پس همان کدهای قبلی حفظ شده‌اند؛ بدنه همان BaseMessageResponse بانک است (isSuccess، statusCode، message، data).
/// </summary>
public static class FacilityStatus
{
    /// <summary>کد HTTP قاعدهٔ کسب‌وکار (FacilityDomainException) ← کد پاسخ.</summary>
    public static EResponseStatusCode ToCode(int httpStatus) => httpStatus switch
    {
        200 => EResponseStatusCode.DoneSuccessfully,
        401 => EResponseStatusCode.UnAuthorized,
        403 => EResponseStatusCode.Forbidden,
        404 => EResponseStatusCode.NotFound,
        409 => EResponseStatusCode.DuplicateKey,
        422 => EResponseStatusCode.InvalidOperation,
        _ when httpStatus >= 500 => EResponseStatusCode.InternalServerError,
        _ => EResponseStatusCode.WrongParameters,
    };

    /// <summary>کد پاسخ ← کد HTTP (Admin.Api و FacilityManagement.Api با همین BaseResult می‌سازند).</summary>
    /// <remarks>با if و نه switch: مقدار عددی اعضای enum بانک را نمی‌دانیم و switch با دو عضو هم‌مقدار کامپایل نمی‌شود.</remarks>
    public static int ToHttp(EResponseStatusCode code)
    {
        if (code == EResponseStatusCode.DoneSuccessfully) return 200;
        if (code == EResponseStatusCode.InvalidOperation) return 422;
        if (code == EResponseStatusCode.BadRequest || code == EResponseStatusCode.WrongParameters) return 400;
        if (code == EResponseStatusCode.UnAuthorized) return 401;
        if (code == EResponseStatusCode.Forbidden) return 403;
        if (code == EResponseStatusCode.NotFound || code == EResponseStatusCode.ItemIsNotFound) return 404;
        if (code == EResponseStatusCode.DuplicateKey) return 409;
        if (code == EResponseStatusCode.TooManyRequests) return 429;
        return 500;
    }
}
