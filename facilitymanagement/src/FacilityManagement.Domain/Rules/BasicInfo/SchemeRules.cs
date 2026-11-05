namespace FacilityManagement.Domain.Rules;

/// <summary>قاعده‌های طرح کلان (SchemeEntity).</summary>
public static class SchemeRules
{
    public static SchemeEntity Create(string code, string title) => new SchemeEntity
    {
        Code = Normalize(code, 2, 30, "کد طرح باید ۲ تا ۳۰ حرف باشد."),
        Title = Normalize(title, 3, 100, "نام طرح باید ۳ تا ۱۰۰ حرف باشد."),
        IsActive = true,
    };

    public static void Rename(this SchemeEntity scheme, string title) =>
        scheme.Title = Normalize(title, 3, 100, "نام طرح باید ۳ تا ۱۰۰ حرف باشد.");

    public static void SetActive(this SchemeEntity scheme, bool isActive) => scheme.IsActive = isActive;

    /// <summary>
    /// حذف نرم. طرح پاک نمی‌شود چون شرکت‌ها، وام‌ها و ردیف‌های گزارش تغییرات به آن اشاره دارند
    /// و با پاک شدنش مبنای محاسبهٔ اعتبارشان را از دست می‌دهند.
    /// «رد حذف آخرین طرح فعال» قاعدهٔ کاربرد است — در Handler بررسی می‌شود، چون شمردن طرح‌های فعال به دیتابیس نیاز دارد.
    /// </summary>
    public static void Deactivate(this SchemeEntity scheme) => scheme.IsActive = false;

    private static string Normalize(string? value, int min, int max, string message)
    {
        value = (value ?? "").Trim();
        return value.Length >= min && value.Length <= max ? value : throw new FacilityDomainException(message);
    }
}
