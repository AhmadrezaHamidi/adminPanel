// انواع داده‌ها، هم‌نام قراردادهای C# (JSON با camelCase).
// Admin: identityservice/src/IdentityService.Application/Contracts — Facility: facilitymanagement/src/FacilityManagement.Contracts

// ── مشترک ──
export type ScopeType = 0 | 1 | 2; // سراسری، شعبه، شرکت
export const ScopeType = { Global: 0, Branch: 1, Company: 2 } as const;
export type Effect = 1 | 2; // Allow، Deny
export interface Paged<T> { items: T[]; totalCount: number; page: number; pageSize: number }
export interface LookupItem { id: string; title: string }
export interface Registrar { panelUserId: number; userName: string; userCode?: string | null; branchName?: string | null; branchCode?: string | null }
export interface StoredFile { id: number; fileName: string; size: number; uploadedAt: string; uploadedBy: string }
export type Decision = 1 | 2; // Approve، Reject
export const Decision = { Approve: 1, Reject: 2 } as const;

// ── احراز هویت (Admin) ──
export interface LoginInput { username: string; password: string; captchaToken: string; captchaValue: string }
/** devValue فقط در توسعه (کپچای DevelopmentHost و Mock) برای «ورود سریع» برمی‌گردد؛ سرویس اصلی آن را نمی‌دهد. */
export interface Captcha { token: string; image: string; devValue?: string }
export interface MeScope { scopeType: ScopeType; scopeId?: string | null }
export interface MePermission { key: string; scopes: MeScope[] }
export interface Me {
  id: number; userName: string; fullName?: string | null; userCode?: string | null;
  branchCode?: string | null; branchName?: string | null;
  roles: { roleId: number; persianTitle: string; scopeType: ScopeType; scopeId?: string | null }[];
  permissions: MePermission[];
  permissionVersion: number;
}
export interface MenuItem { id: number; title: string; enTitle?: string | null; url?: string | null; iconName?: string | null; requiredPermission?: string | null; children: MenuItem[] }

// ── مدیریت کاربران (Admin) ──
export type RoleKind = 0 | 1;
export interface RoleAssignmentInput { roleId: number; scope: MeScope }
export interface RoleAssignment { roleId: number; roleTitle: string; scopeType: ScopeType; scopeId?: string | null; scopeTitle?: string | null }
export interface PanelUserListItem {
  id: number; userName: string; fullName?: string | null; userCode?: string | null; branchCode?: string | null; branchName?: string | null;
  isActive: boolean; creationTime: string; lastLoginAt?: string | null; roles: RoleAssignment[];
}
export interface PermissionOverride { permissionId: number; key: string; title: string; effect: Effect; scopeType: ScopeType; scopeId?: string | null }
export interface PanelUserDetails extends PanelUserListItem { email?: string | null; lastPermissionChangeAt?: string | null; overrides: PermissionOverride[]; rowVersion: string }
export interface CreatePanelUserInput {
  userName: string; password: string; fullName: string; userCode: string; branchCode: string; branchName: string; email?: string | null;
  assignments: RoleAssignmentInput[];
}
export interface UpdatePanelUserInput { fullName: string; userCode: string; branchCode: string; branchName: string; email?: string | null; rowVersion: string }
export interface PermissionItem { id: number; key: string; serviceName: string; parentId?: number | null; kind: 0 | 1 | 2; title: string; description?: string | null; isActive: boolean }
export interface AccessMatrixRole { roleId: number; persianTitle: string; kind: RoleKind; isSystem: boolean; permissionIds: number[]; rowVersion: string }
export interface AccessMatrix { roles: AccessMatrixRole[]; permissions: PermissionItem[] }
export interface RoleLookup { id: number; persianTitle: string; kind: RoleKind; allowedScopeType: ScopeType }
export interface SecurityAuditItem { id: number; at: string; action: string; actorName?: string | null; targetType: string; targetId?: string | null; before?: string | null; after?: string | null }
export interface CreateRoleInput { title: string; persianTitle: string; description?: string | null; allowedScopeType: ScopeType; permissionIds: number[] }
export interface UpdateCompanyInput extends Omit<CreateCompanyInput, 'schemeId' | 'nationalId' | 'branchCode'> { rowVersion: string }

// ── اطلاعات پایه (Facility) ──
export type ContractType = 1 | 2; // قرض‌الحسنه، مرابحه
export interface Scheme { id: number; code: string; title: string; isActive: boolean }
export interface UsablePercent { termMonths: number; contractType: ContractType; rate: number; usablePercent: number }
export interface BasicInfo {
  schemeId: number; contractTypes: ContractType[]; qardHasanRate: number; murabahaRates: number[]; repaymentTermsMonths: number[];
  salaryFromSepahMultiplierYes: number; salaryFromSepahMultiplierNo: number; contractDurationMonths: number; graceMonthsAfterExpiry: number;
  maxPlansPerCompany: number; personnelIntroductionDelayMonths: number; waitingPeriodDays: number; usableTable: UsablePercent[]; rowVersion: string;
  /** Q14: مرحلهٔ «تأیید شعبهٔ دیجیتال» بعد از تأیید اعتبارات فعال است؟ */
  digitalApprovalEnabled: boolean;
}
export interface Plan { id: number; contractType: ContractType; rate: number; termMonths: number; usablePercent: number; title: string }
export type ReasonType = 1 | 2 | 3 | 4 | 5 | 6;
export const ReasonType = { ContractCancel: 1, LoanReject: 2, RemoteGrantDenied: 3, LoanCancel: 4, PersonnelReject: 5, DocumentType: 6 } as const;
export interface Reason { id: number; type: ReasonType; title: string; isActive: boolean; sortOrder: number }

// ── شرکت‌ها ──
export type CompanyStatus = 1 | 2 | 3 | 4; // فعال، لغوشده، منقضی، حذف‌شده
export interface CompanyListItem {
  id: number; name: string; nationalId: string; agreementNumber: string; contractDate: string; planCount: number;
  registrar: Registrar; status: CompanyStatus; branchCode: string;
}
export interface CompanySearchResult { page: Paged<CompanyListItem>; activeCount: number; registeredCount: number }
export interface Cancellation { cancelDate: string; reason: string; description: string; file?: StoredFile | null; cancelledBy: Registrar; cancelledAt: string }
export interface CompanyDetails {
  id: number; schemeId: number; name: string; nationalId: string; agreementNumber: string; accountNumber: string;
  contractDate: string; accountOpeningDate: string; accountOpeningDayOfMonth: number; salaryFromSepah: boolean;
  plans: { planId: number; title: string }[]; agreementFile?: StoredFile | null; registrar: Registrar; createdAt: string;
  status: CompanyStatus; cancellation?: Cancellation | null; branchCode: string; rowVersion: string;
}
export interface CreateCompanyInput {
  schemeId: number; name: string; nationalId: string; agreementNumber: string; accountNumber: string;
  contractDate: string; accountOpeningDate: string; salaryFromSepah: boolean; planIds: number[]; branchCode?: string | null;
  agreementFile?: File | null;
}
export interface CancelContractInput { cancelDate: string; reasonId: number; description: string; letterFile?: File | null }
export interface MonthlyBalance { month: string; averageBalance?: number | null; remainingCredit?: number | null; documentCount: number; hasDocuments: boolean; lastEditedBy?: Registrar | null; lastEditedAt?: string | null; usedCredit?: number }
export interface CompanyBalances { companyId: number; months: MonthlyBalance[]; rowVersion: string }
export interface BalanceDocument { id: number; month?: string | null; documentType: string; description?: string | null; file: StoredFile }

// ── پرسنل ──
export type PersonnelStatus = 1 | 2 | 3 | 4; // در انتظار مدیر، تأییدشده، ردشده، حذف‌شده
export const PersonnelStatus = { PendingManager: 1, Approved: 2, Rejected: 3, Deleted: 4 } as const;
export interface PersonnelListItem {
  id: number; priority: number; fullName: string; nationalCode: string; mobile: string; personnelCode: string; hireDate: string;
  status: PersonnelStatus; rejectReason?: string | null; createdAt: string; decidedAt?: string | null; registrar: Registrar; isLocked: boolean;
}
export interface PersonnelHistory { from?: PersonnelStatus | null; to: PersonnelStatus; reason?: string | null; description?: string | null; by: Registrar; at: string }
export interface PersonnelDetails extends Omit<PersonnelListItem, 'rejectReason' | 'createdAt' | 'decidedAt' | 'registrar'> { companyId: number; history: PersonnelHistory[]; rowVersion: string }
export interface PersonnelInput { fullName: string; nationalCode: string; mobile: string; personnelCode: string; hireDate: string; priority: number }
export interface PersonnelSearch { companyId: number; term?: string; status?: PersonnelStatus; hireDateFrom?: string; hireDateTo?: string; onlyAvailableForLoan?: boolean; page?: number; pageSize?: number }
export interface PersonnelImportResult { batchId: number; totalRows: number; accepted: number; rejected: number; errors: { row: number; column: string; message: string }[] }

// ── وام ──
export type LoanStatus = 1 | 2 | 3 | 4 | 5 | 6 | 7 | 8;
export const LoanStatus = { PendingManager: 1, RejectedByManager: 2, PendingCredit: 3, RejectedByCredit: 4, PendingDigital: 5, RejectedByDigital: 6, Approved: 7, Cancelled: 8 } as const;
export type PostStage = 1 | 2 | 3 | 4;
export type AllocationMode = 1 | 2; // یکسان، متفاوت
export type Eligibility = 1 | 2 | 3 | 4;
export const Eligibility = { IntroductionNotYetAllowed: 1, NotTransferDay: 2, Allowed: 3, ContractInactive: 4 } as const;
export interface PlanCredit { planId: number; title: string; contractType: string; rate: number; termMonths: number; shareOfAverage: number; usablePercent: number; createdCredit: number; allocated: number; remainingThisMonth: number }
export interface CompanyCredit { companyId: number; baseDate: string; banner: { status: Eligibility; message: string; allowedDayOfMonth?: number | null }; monthRemainingCredit: number; totalAverageBase: number; currentMonthAverage?: number | null; plans: PlanCredit[] }
export interface LoanItemInput { personnelId: number; amount?: number | null; paymentOrder?: number | null }
export interface LoanRequestInput { planId: number; baseDate: string; mode: AllocationMode; amount?: number | null; items: LoanItemInput[]; description?: string | null }
export type HintLevel = 1 | 2 | 3 | 4; // اطلاع، موفق، هشدار، خطا
export interface LoanPreview { selectedCount: number; total: number; remainingCredit: number; isAllowed: boolean; maxCoverablePeople?: number | null; suggestedMaxAmount?: number | null; messages: { level: HintLevel; text: string }[] }
export interface LoanRequestListItem {
  id: number; batchId: number; companyId: number; companyName: string; branchCode: string; personnelId: number; personnelName: string; personnelCode: string;
  planTitle: string; amount: number; paymentOrder: number; createdAt: string; decidedAt?: string | null; status: LoanStatus;
  postStage?: PostStage | null; description?: string | null; documentCount: number; canCancel: boolean;
}
export interface LoanBatch { batchId: number; companyId: number; planId: number; mode: AllocationMode; total: number; requests: LoanRequestListItem[] }
export interface LoanSearch { companyId?: number; branchCode?: string; status?: LoanStatus; planId?: number; from?: string; to?: string; term?: string; page?: number; pageSize?: number }
export interface DecisionInput { requestIds: number[]; decision: Decision; reasonId?: number | null; description?: string | null; attachment?: File | null }
export interface DecisionResult { processed: number; skipped: { requestId: number; reason: string }[] }
export interface PendingCounts { personnelApproval?: number | null; managerApproval?: number | null; creditApproval?: number | null; digitalApproval?: number | null }

// ── داشبورد و گزارش ──
export interface Dashboard {
  kpis: { activeCompanies: number; totalRequests: number; approvedAmount: number; pendingAmount: number };
  requestStatus: { approved: number; pending: number; rejected: number };
  planShare: { planId: number; planTitle: string; requestCount: number }[];
  creditVsAllocated: { groupId: string; groupTitle: string; createdCredit: number; allocated: number }[];
  contractsByMonth: { month: string; companyCount: number; companyNames: string[] }[];
  monthlyAllocation: { companyId: number; companyName: string; amountByMonth: Record<string, number> }[];
  removedCompanies: { companyId: number; companyName: string; removedAt: string; averageBalance?: number | null; allocatedTotal: number; requestCount: number; approvalRate: number }[];
}
export type ExportReport = 'Companies' | 'Personnel' | 'LoanRequests' | 'MonthlyAverages' | 'RemovedCompanies';
export type ChangeLogCategory = 1 | 2 | 3 | 4; // شرکت، پرسنل، وام، کاربر
export interface ChangeLogItem { id: number; at: string; user: Registrar; category: ChangeLogCategory; action: string; details: string; before?: string | null; after?: string | null; companyId?: number | null; canRestore: boolean; restoredAt?: string | null }
export interface DownloadedFile { fileName: string; contentType: string; content: Blob }
