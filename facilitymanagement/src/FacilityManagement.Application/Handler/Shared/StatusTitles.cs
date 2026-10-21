namespace FacilityManagement.Application.Handler.Shared;

/// <summary>عنوان فارسی وضعیت‌ها برای خروجی اکسل.</summary>
public static class StatusTitles
{
    public static string Of(CompanyStatus s) => s switch
    {
        CompanyStatus.Active => "فعال",
        CompanyStatus.Cancelled => "لغو قرارداد",
        CompanyStatus.Expired => "منقضی",
        _ => "حذف‌شده",
    };

    public static string Of(PersonnelStatus s) => s switch
    {
        PersonnelStatus.PendingManager => "در انتظار تأیید (قدیمی)",
        PersonnelStatus.Approved => "فعال",
        PersonnelStatus.Rejected => "ردشده",
        _ => "حذف‌شده",
    };

    public static string Of(LoanRequestStatus s) => s switch
    {
        LoanRequestStatus.PendingManager => "در انتظار تأیید مدیر شرکت",
        LoanRequestStatus.RejectedByManager => "رد توسط مدیر شرکت",
        LoanRequestStatus.PendingCredit => "در انتظار تأیید اعتبارات",
        LoanRequestStatus.RejectedByCredit => "رد توسط اعتبارات",
        LoanRequestStatus.PendingDigital => "در انتظار تأیید شعبهٔ دیجیتال (قدیمی)",
        LoanRequestStatus.RejectedByDigital => "رد توسط شعبهٔ دیجیتال (قدیمی)",
        LoanRequestStatus.Approved => "تأییدشده",
        _ => "لغوشده",
    };
}
