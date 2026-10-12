namespace IdentityService.Domain.Authorization;

/// <summary>
/// کلیدهای مجوز سرویس Facility (طرح نگین میثاق) — یک کلید به‌ازای هر ردیف ماتریس سند.
/// دامنهٔ داده (همه / شعبهٔ خود / شرکت خود) در کلید نیست؛ از دامنهٔ انتساب نقش می‌آید.
/// کلید منتشرشده تغییر نام نمی‌دهد. همین ثابت‌ها باید در Facility هم استفاده شوند (پکیج مشترک).
/// </summary>
public static class FacilityPermissionKeys
{
    // ── اطلاعات پایه طرح ──
    public const string BasicInfoView = "facility.basic-info.view";
    public const string BasicInfoEdit = "facility.basic-info.edit";

    // ── مدیریت شرکت‌ها ──
    public const string CompaniesView = "facility.companies.view";
    public const string CompaniesCreate = "facility.companies.create";
    public const string CompaniesBalanceEdit = "facility.companies.balance.edit";
    public const string CompaniesDocumentsView = "facility.companies.documents.view";
    public const string CompaniesDocumentsUpload = "facility.companies.documents.upload";
    public const string CompaniesDocumentsDelete = "facility.companies.documents.delete";
    public const string CompaniesContractCancel = "facility.companies.contract.cancel";

    // ── پرسنل شرکت ──
    public const string PersonnelView = "facility.personnel.view";
    public const string PersonnelManage = "facility.personnel.manage";
    public const string PersonnelApprove = "facility.personnel.approve";

    // ── تخصیص وام ──
    public const string LoansView = "facility.loans.view";
    public const string LoansCreditView = "facility.loans.credit.view";
    public const string LoansCreate = "facility.loans.create";
    public const string LoansMembersEdit = "facility.loans.members.edit";
    public const string LoansCancel = "facility.loans.cancel";
    public const string LoansManagerApprove = "facility.loans.manager-approve";

    // ── تأیید اعتبارات و تأیید شعبهٔ دیجیتال ──
    public const string CreditApprovalView = "facility.credit-approval.view";
    public const string CreditApprovalDecide = "facility.credit-approval.decide";
    public const string DigitalApprovalDecide = "facility.digital-approval.decide";

    // ── داشبورد مدیریتی ──
    public const string DashboardView = "facility.dashboard.view";
    public const string DashboardExport = "facility.dashboard.export";

    // ── گزارش تغییرات ──
    public const string AuditView = "facility.audit.view";
    public const string AuditExport = "facility.audit.export";
    public const string AuditRestore = "facility.audit.restore";
}
