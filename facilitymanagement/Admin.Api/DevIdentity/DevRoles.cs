using FacilityManagement.Application.Authorization;
using K = FacilityManagement.Application.Authorization.FacilityPermissionKeys;

namespace Admin.Api.DevIdentity;

/// <summary>
/// نقش‌های Identity جعلی و کلیدهای هر نقش؛ همان ماتریس پیش‌فرض Identity (identityservice/Database/02_panel_access_seed.sql)
/// و همان نقش‌هایی که تست‌های Handler استفاده می‌کنند (FacilityTestHost.RoleKeys).
/// </summary>
public static class DevRoles
{
    public const string Admin = "admin";
    public const string Digital = "digital";
    public const string Branch = "branch";
    public const string Manager = "manager";
    public const string Hr = "hr";

    public static readonly IReadOnlyList<string> All = new[] { Admin, Digital, Branch, Manager, Hr };

    private static readonly Dictionary<string, string[]> KeysByRole = new Dictionary<string, string[]>
    {
        [Admin] = typeof(K).GetFields().Where(f => f.IsLiteral && f.FieldType == typeof(string)).Select(f => (string)f.GetRawConstantValue()!).ToArray(),
        [Digital] = new[]
        {
            K.CompaniesView, K.CompaniesDocumentsView, K.PersonnelView, K.LoansView, K.LoansCreditView, K.ManagerApprovalView,
            K.CreditApprovalView, K.DashboardView, K.DashboardExport, K.AuditView, K.AuditExport,
        },
        [Branch] = new[]
        {
            K.CompaniesView, K.CompaniesCreate, K.CompaniesEdit, K.CompaniesBalanceEdit, K.CompaniesDocumentsView, K.CompaniesDocumentsUpload,
            K.CompaniesContractCancel, K.LoansView, K.LoansCreditView, K.CreditApprovalView, K.CreditApprovalApprove, K.CreditApprovalReject,
            K.CreditApprovalStage, K.DashboardView, K.DashboardExport, K.AuditView, K.AuditExport,
        },
        [Manager] = new[]
        {
            K.PersonnelView, K.PersonnelCreate, K.PersonnelEdit, K.PersonnelDelete, K.PersonnelUpload, K.LoansView,
            K.LoansCreditView, K.LoansCreate, K.LoansMembersEdit, K.LoansCancel, K.ManagerApprovalView, K.ManagerApprovalApprove,
            K.ManagerApprovalReject, K.DashboardView, K.DashboardExport, K.AuditView, K.AuditExport,
        },
        [Hr] = new[]
        {
            K.PersonnelView, K.PersonnelCreate, K.PersonnelEdit, K.PersonnelDelete, K.PersonnelUpload, K.LoansView, K.LoansCreditView,
            K.LoansCreate, K.LoansMembersEdit,
        },
    };

    public static IReadOnlySet<string> Keys(string role) =>
        new HashSet<string>(KeysByRole[role], StringComparer.OrdinalIgnoreCase);
}
