import type * as T from './types';

/** خطای API: status مثل HTTP (401 نشست باطل، 403 بدون مجوز، 404، 400 اعتبارسنجی/قاعده). */
export class ApiError extends Error {
  constructor(message: string, public readonly status: number) {
    super(message);
    this.name = 'ApiError';
  }
}

/**
 * همهٔ Endpointهای پنل (Admin + Facility) به‌صورت متد. دو پیاده‌سازی:
 *   - HttpPanelApi: سرویس‌های واقعی (مسیرها مثل Docs/API-Catalog.md)
 *   - MockPanelApi: بک‌اند شبیه‌سازی‌شده با همان قواعد (برای اجرای مستقل و تست‌ها)
 */
export interface PanelApi {
  auth: {
    captcha(): Promise<T.Captcha>;
    login(input: T.LoginInput): Promise<void>;
    me(): Promise<T.Me>;
    menu(): Promise<T.MenuItem[]>;
    logout(): Promise<void>;
    changePassword(input: { currentPassword: string; newPassword: string; confirmNewPassword: string }): Promise<void>;
  };
  users: {
    /** true فقط در Mock: دسترسی جدا به‌ازای هر کاربر (اعطا/سلب) و لاگ امنیتی.
     * Identity (مدل بدون جدول جدید) این دو را ندارد، پس در حالت واقعی نمایش داده نمی‌شوند.
     * تعریف/ویرایش کاربر، نقش، بازنشانی رمز و خروج اجباری در هر دو حالت هست. */
    readonly fullAdmin: boolean;
    search(q: { term?: string; isActive?: boolean; page?: number; pageSize?: number }): Promise<T.Paged<T.PanelUserListItem>>;
    get(id: number): Promise<T.PanelUserDetails>;
    create(input: T.CreatePanelUserInput): Promise<T.PanelUserDetails>;
    update(id: number, input: T.UpdatePanelUserInput): Promise<T.PanelUserDetails>;
    setActive(id: number, isActive: boolean): Promise<void>;
    updateAssignments(id: number, assignments: T.RoleAssignmentInput[], rowVersion: string): Promise<T.PanelUserDetails>;
    updateOverrides(id: number, overrides: { permissionId: number; effect: T.Effect; scope: T.MeScope }[], rowVersion: string): Promise<T.PanelUserDetails>;
    resetPassword(id: number, newPassword: string): Promise<void>;
    revokeSessions(id: number): Promise<void>;
    roleLookup(): Promise<T.RoleLookup[]>;
    accessMatrix(): Promise<T.AccessMatrix>;
    saveAccessMatrix(roles: { roleId: number; permissionIds: number[]; rowVersion: string }[]): Promise<T.AccessMatrix>;
    securityAudit(q: { term?: string; page?: number; pageSize?: number }): Promise<T.Paged<T.SecurityAuditItem>>;
    createRole(input: T.CreateRoleInput): Promise<T.RoleLookup>;
  };
  basicInfo: {
    schemes(): Promise<T.Scheme[]>;
    get(schemeId: number): Promise<T.BasicInfo>;
    update(schemeId: number, input: Omit<T.BasicInfo, 'schemeId'>): Promise<T.BasicInfo>;
    plans(schemeId: number): Promise<T.Plan[]>;
    /** فهرست‌ها مال هر طرح‌اند (BasicInfo/Schemes/{schemeId}/Reasons)؛ schemeId پیش‌فرض ۱ = نگین میثاق. */
    reasons(type: T.ReasonType, schemeId?: number): Promise<T.Reason[]>;
    createReason(type: T.ReasonType, title: string, schemeId?: number): Promise<T.Reason>;
    deleteReason(id: number, schemeId?: number): Promise<void>;
  };
  companies: {
    search(q: { term?: string; status?: T.CompanyStatus; page?: number; pageSize?: number }): Promise<T.CompanySearchResult>;
    lookup(term?: string): Promise<T.LookupItem[]>;
    get(id: number): Promise<T.CompanyDetails>;
    create(input: T.CreateCompanyInput): Promise<T.CompanyDetails>;
    update(id: number, input: T.UpdateCompanyInput): Promise<T.CompanyDetails>;
    agreementFile(id: number): Promise<T.DownloadedFile>;
    downloadDocument(id: number, documentId: number): Promise<T.DownloadedFile>;
    cancel(id: number, input: T.CancelContractInput): Promise<T.CompanyDetails>;
    remove(id: number, description: string): Promise<void>;
    balances(id: number): Promise<T.CompanyBalances>;
    saveBalances(id: number, months: { month: string; averageBalance: number | null }[], rowVersion: string): Promise<T.CompanyBalances>;
    documents(id: number, month?: string): Promise<T.BalanceDocument[]>;
    uploadDocuments(id: number, input: { month?: string; documentTypeId: number; description?: string; files: File[] }): Promise<T.BalanceDocument[]>;
    deleteDocument(id: number, documentId: number): Promise<void>;
  };
  personnel: {
    search(q: T.PersonnelSearch): Promise<T.Paged<T.PersonnelListItem>>;
    get(id: number): Promise<T.PersonnelDetails>;
    create(companyId: number, input: T.PersonnelInput): Promise<T.PersonnelDetails>;
    update(id: number, input: T.PersonnelInput & { rowVersion: string }): Promise<T.PersonnelDetails>;
    remove(id: number, description: string, file: File | null): Promise<void>;
    importTemplate(): Promise<T.DownloadedFile>;
    import(companyId: number, file: File): Promise<T.PersonnelImportResult>;
    decide(input: { personnelIds: number[]; decision: T.Decision; reasonId?: number | null; description?: string | null }): Promise<number>;
  };
  loans: {
    credit(companyId: number, baseDate?: string): Promise<T.CompanyCredit>;
    preview(companyId: number, input: Omit<T.LoanRequestInput, 'description'>): Promise<T.LoanPreview>;
    create(companyId: number, input: T.LoanRequestInput): Promise<T.LoanBatch>;
    search(q: T.LoanSearch): Promise<T.Paged<T.LoanRequestListItem>>;
    addMember(batchId: number, item: T.LoanItemInput): Promise<T.LoanBatch>;
    removeMember(batchId: number, requestId: number): Promise<T.LoanBatch>;
    cancel(id: number, reasonId: number, description: string): Promise<T.LoanRequestListItem>;
  };
  approvals: {
    managerQueue(q: { companyId?: number; status?: T.LoanStatus }): Promise<T.Paged<T.LoanRequestListItem>>;
    managerDecide(input: Omit<T.DecisionInput, 'attachment'>): Promise<T.DecisionResult>;
    creditQueue(q: { companyId?: number; status?: T.LoanStatus }): Promise<T.Paged<T.LoanRequestListItem>>;
    creditDecide(input: T.DecisionInput): Promise<T.DecisionResult>;
    /** Q14: فقط وقتی «تأیید شعبهٔ دیجیتال» در اطلاعات پایه فعال است درخواستی اینجا می‌آید. */
    digitalQueue(q: { companyId?: number; status?: T.LoanStatus }): Promise<T.Paged<T.LoanRequestListItem>>;
    digitalDecide(input: T.DecisionInput): Promise<T.DecisionResult>;
    setPostStage(requestId: number, stage: T.PostStage, reasonId?: number | null, description?: string | null): Promise<T.LoanRequestListItem>;
    pendingCounts(): Promise<T.PendingCounts>;
  };
  dashboard: {
    get(q?: { from?: string; to?: string }): Promise<T.Dashboard>;
    export(report: T.ExportReport): Promise<T.DownloadedFile>;
  };
  changeLogs: {
    search(q: { category?: T.ChangeLogCategory; companyId?: number; page?: number; pageSize?: number }): Promise<T.Paged<T.ChangeLogItem>>;
    restore(id: number, description: string): Promise<T.ChangeLogItem>;
    export(q: { category?: T.ChangeLogCategory }): Promise<T.DownloadedFile>;
  };
}
