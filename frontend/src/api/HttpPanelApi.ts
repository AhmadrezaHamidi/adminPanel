import { ApiError, type PanelApi } from './PanelApi';
import type * as T from './types';

/**
 * اتصال به سرویس‌های واقعی. Vite در حالت real مسیرها را پروکسی می‌کند:
 *   /api/admin/*    → Admin.Api         /api/facility/* → Facility Admin.Api
 * احراز هویت با JWT در هدر Authorization: Bearer (کوکی فرستاده نمی‌شود). پاسخ‌ها: { isSuccess, statusCode, message, data }.
 * ⚠ قالب پاسخ پایهٔ OmidBank را با این تطبیق بده (unwrap پایین).
 */
const ADMIN = '/api/admin';
/** کنترلر مدیریت کاربران Identity (Admin.Api/Controllers/V2/UserManagement) با [RequirePermission]. */
const UM = `${ADMIN}/UserManagement`;
const FAC = '/api/facility';
/** Admin.Api: کنترلرهای Authentication و UserManagement فقط [ApiVersion("2")] هستند و نسخهٔ پیش‌فرض 1 است؛
 * بدون هدر x-api-version: 2 درخواست رد می‌شود. Panel/Profile هم روی Identity ِ Stage بدون این هدر 500 می‌دهد،
 * پس همهٔ مسیرهای Admin.Api (Authentication، UserManagement، Panel) هدر نسخهٔ ۲ را می‌گیرند. */
const ADMIN_V2 = [`${ADMIN}/Authentication/`, `${UM}/`, `${ADMIN}/Panel/`];
export const apiVersionHeaders = (url: string): Record<string, string> =>
  ADMIN_V2.some((p) => url.startsWith(p)) ? { 'x-api-version': '2' } : {};

/** تب‌های پنل و کلید دیدن هر کدام: همان ردیف‌های PanelMenu در identityservice/Database/02_panel_access_seed.sql. */
export const PANEL_TABS = [
  { id: 1, title: 'اطلاعات پایه طرح', url: '/basic-info', key: 'facility.basic-info.view' },
  { id: 2, title: 'مدیریت شرکت‌ها', url: '/companies', key: 'facility.companies.view' },
  { id: 3, title: 'پرسنل شرکت', url: '/personnel', key: 'facility.personnel.view' },
  { id: 4, title: 'تخصیص وام', url: '/loan-allocation', key: 'facility.loans.view' },
  { id: 5, title: 'تأیید مدیر شرکت', url: '/manager-approval', key: 'facility.manager-approval.view' },
  { id: 6, title: 'تأیید اعتبارات', url: '/credit-approval', key: 'facility.credit-approval.view' },
  { id: 7, title: 'داشبورد مدیریتی', url: '/dashboard', key: 'facility.dashboard.view' },
  { id: 8, title: 'مدیریت کاربران', url: '/user-management', key: 'admin.users.read' },
  { id: 9, title: 'گزارش تغییرات', url: '/change-log', key: 'facility.audit.view' },
] as const;

/** پاسخ GET Panel/Profile (Admin.Api/Controllers/PanelAccessController.cs). */
export interface PanelMe {
  panelUserId: number; userName: string; fullName?: string | null; userCode?: string | null;
  branchCode?: string | null; branchName?: string | null; scopeType: T.ScopeType; scopeId?: string | null; keys: string[];
}

/** Panel/Profile ← Me فرانت: هر کلید یک دامنه دارد (دامنهٔ کاربر)، چون نقش‌های یک کاربر هم‌دامنه‌اند. */
export function toMe(p: PanelMe): T.Me {
  const scope: T.MeScope = { scopeType: p.scopeType, scopeId: p.scopeId ?? null };
  return {
    id: p.panelUserId, userName: p.userName, fullName: p.fullName, userCode: p.userCode, branchCode: p.branchCode, branchName: p.branchName,
    roles: [], permissions: p.keys.map((key) => ({ key, scopes: [scope] })), permissionVersion: 0,
  };
}

/** منو از روی کلیدها؛ Identity منوی جدا برنمی‌گرداند. */
export function menuFromKeys(keys: string[]): T.MenuItem[] {
  return PANEL_TABS.filter((t) => keys.includes(t.key)).map((t) => ({ id: t.id, title: t.title, url: t.url, requiredPermission: t.key, children: [] }));
}

/** متدهایی که Identity (مدل حداقلی) endpoint ندارد. */
const notSupported = (): Promise<never> => Promise.reject(new ApiError('این عملیات در Identity پیاده نشده است.', 501));

interface UmPaged<I> { items: I[]; total: number; page: number; pageSize: number }
interface UmUserRole { roleId: number; persianTitle: string; allowedScopeType: number }
interface UmUser {
  id: number; userName: string; email?: string | null; personId: number; isActive: boolean; creationTime: string;
  fullName?: string | null; userCode?: string | null; branchCode?: string | null; branchName?: string | null; companyId?: string | null;
  roles?: UmUserRole[];
}
interface UmRole { id: number; title: string; persianTitle: string; description?: string | null; isActive: boolean; allowedScopeType?: number; accessIds?: number[]; userNames?: string[] }
interface UmMatrix { menus: { id: number; title: string }[]; roles: { roleId: number; title: string; persianTitle: string; kind: number; menuIds: number[] }[] }

const toScope = (s: number): T.ScopeType => (s === 1 ? 1 : s === 2 ? 2 : 0);
/** دامنهٔ هر نقش از روی کاربر: نقش شعبه ← BranchCode، نقش شرکت ← CompanyId (مدل Identity: دامنه روی PanelUser). */
const toUser = (u: UmUser): T.PanelUserDetails => ({
  id: u.id, userName: u.userName, email: u.email, isActive: u.isActive, creationTime: u.creationTime,
  fullName: u.fullName ?? null, userCode: u.userCode ?? null, branchCode: u.branchCode ?? null, branchName: u.branchName ?? null,
  roles: (u.roles ?? []).map((r) => {
    const scopeType = toScope(r.allowedScopeType);
    return { roleId: r.roleId, roleTitle: r.persianTitle, scopeType, scopeId: scopeType === 1 ? u.branchCode ?? null : scopeType === 2 ? u.companyId ?? null : null };
  }),
  overrides: [], rowVersion: '',
});
/** شرکت کاربر از انتساب نقش شرکت (فرم یک نقش دارد). */
const companyOf = (assignments: T.RoleAssignmentInput[]): string | null =>
  assignments.find((a) => a.scope.scopeType === 2)?.scope.scopeId ?? null;
/** سقف PageSize در قرارداد Facility؛ صف‌ها و فهرست پرسنل یکجا نمایش داده می‌شوند. */
const MAX_PAGE = 100;

type Query = Record<string, string | number | boolean | null | undefined>;

function qs(q?: Query): string {
  if (!q) return '';
  const p = new URLSearchParams();
  Object.entries(q).forEach(([k, v]) => { if (v !== undefined && v !== null && v !== '') p.append(k, String(v)); });
  const s = p.toString();
  return s ? `?${s}` : '';
}

/** پیام کدهای وضعیت پاسخ پایهٔ Identity (EResponseStatusCode) وقتی پیام فارسی همراهش نیست. */
const STATUS_MESSAGES: Record<string, string> = {
  InvalidPassword: 'نام کاربری یا رمز عبور نادرست است.',
  BadRequest: 'درخواست نامعتبر است.',
  Unauthorized: 'نشست نامعتبر است؛ دوباره وارد شوید.',
  ItemIsNotFound: 'مورد یافت نشد.',
  WrongParameters: 'مقادیر ورودی نامعتبر است.',
  Failed: 'عملیات انجام نشد.',
  InternalServerError: 'خطای سرور',
};

/** پیام خطا از پاسخ: پیام سرویس، خطاهای اعتبارسنجی ASP.NET (ProblemDetails.errors) یا متن کد وضعیت. */
export function errorMessage(body: unknown): string {
  const b = (body ?? {}) as { message?: unknown; errors?: Record<string, unknown>; title?: unknown };
  if (b.errors && typeof b.errors === 'object') {
    const messages = Object.values(b.errors).flat().filter((m): m is string => typeof m === 'string');
    if (messages.length) return messages.join(' ');
  }
  if (typeof b.message === 'string' && b.message) return STATUS_MESSAGES[b.message] ?? b.message;
  return 'خطای سرور';
}

export async function unwrap<R>(res: Response): Promise<R> {
  if (res.status === 401) throw new ApiError('نشست نامعتبر است؛ دوباره وارد شوید.', 401);
  if (res.status === 403) throw new ApiError('به این بخش دسترسی ندارید.', 403);
  const body = res.headers.get('content-type')?.includes('json') ? await res.json() : null;
  const ok = res.ok && (body?.isSuccess ?? true);
  if (!ok) {
    const status = res.ok ? (body?.statusCode >= 400 ? body.statusCode : 400) : res.status;
    throw new ApiError(errorMessage(body), status);
  }
  return (body?.data ?? body) as R;
}

const TOKEN_KEY = 'panel.token';

function readStoredToken(): string | null {
  try { return sessionStorage.getItem(TOKEN_KEY); } catch { return null; }
}

/** توکن JWT ورود: در sessionStorage می‌ماند (با بستن تب پاک می‌شود) و در هدر Authorization: Bearer فرستاده می‌شود. */
let authToken: string | null = readStoredToken();

export function setAuthToken(token: string | null): void {
  authToken = token;
  try {
    if (token) sessionStorage.setItem(TOKEN_KEY, token);
    else sessionStorage.removeItem(TOKEN_KEY);
  } catch { /* حالت خصوصی مرورگر */ }
}

export const getAuthToken = (): string | null => authToken;

const authHeaders = (): Record<string, string> => (authToken ? { Authorization: `Bearer ${authToken}` } : {});

async function call<R>(method: string, url: string, body?: unknown): Promise<R> {
  const init: RequestInit = { method, credentials: 'omit', headers: { ...apiVersionHeaders(url), ...authHeaders() } };
  if (body instanceof FormData) init.body = body;
  else if (body !== undefined) {
    init.body = JSON.stringify(body);
    (init.headers as Record<string, string>)['Content-Type'] = 'application/json';
  }
  const res = await fetch(url, init);
  if (res.status === 401) setAuthToken(null);
  return unwrap<R>(res);
}

async function download(url: string): Promise<T.DownloadedFile> {
  const res = await fetch(url, { credentials: 'omit', headers: { ...apiVersionHeaders(url), ...authHeaders() } });
  if (!res.ok) await unwrap(res);
  const cd = res.headers.get('content-disposition') ?? '';
  const name = /filename\*?=(?:UTF-8'')?"?([^";]+)/i.exec(cd)?.[1] ?? 'download';
  return { fileName: decodeURIComponent(name), contentType: res.headers.get('content-type') ?? '', content: await res.blob() };
}

function form(fields: Record<string, unknown>): FormData {
  const f = new FormData();
  Object.entries(fields).forEach(([k, v]) => {
    if (v === undefined || v === null) return;
    if (Array.isArray(v)) v.forEach((x) => f.append(k, x instanceof File ? x : String(x)));
    else f.append(k, v instanceof File ? v : String(v));
  });
  return f;
}

export function createHttpPanelApi(): PanelApi {
  return {
    auth: {
      captcha: () => call('GET', `${ADMIN}/Authentication/Generate`),
      login: async (input) => {
        const result = await call<{ token?: string } | null>('POST', `${ADMIN}/Authentication/Login`, input);
        if (result?.token) setAuthToken(result.token);
      },
      me: async () => toMe(await call<PanelMe>('GET', `${ADMIN}/Panel/Profile`)),
      menu: async () => menuFromKeys((await call<PanelMe>('GET', `${ADMIN}/Panel/Profile`)).keys),
      // Logout پروژه GET است (مثل Base).
      logout: async () => {
        try { await call('GET', `${ADMIN}/Authentication/Logout`); } finally { setAuthToken(null); }
      },
      changePassword: (input) => call('POST', `${ADMIN}/Authentication/ChangePassword`, input),
    },
    users: {
      fullAdmin: false,
      // قرارداد Identity: PagedResult { items, total, page, pageSize } و PanelUserListItem بدون نقش/شعبه
      search: async (q) => {
        const r = await call<UmPaged<UmUser>>('GET', `${UM}/PanelUsers${qs({ term: q.term, page: q.page ?? 1, pageSize: q.pageSize ?? 20 })}`);
        return { items: r.items.map(toUser), totalCount: r.total, page: r.page, pageSize: r.pageSize };
      },
      get: async (id) => toUser(await call<UmUser>('GET', `${UM}/PanelUsers/${id}`)),
      // تعریف کاربر: خروجی شناسه ← جزئیات
      create: async (input) => {
        const id = await call<number>('POST', `${UM}/PanelUsers`, {
          userName: input.userName, password: input.password, fullName: input.fullName, userCode: input.userCode || null,
          branchCode: input.branchCode || null, branchName: input.branchName || null, email: input.email ?? null,
          roleIds: input.assignments.map((a) => a.roleId), companyId: companyOf(input.assignments),
        });
        return toUser(await call<UmUser>('GET', `${UM}/PanelUsers/${id}`));
      },
      update: async (id, input) => toUser(await call<UmUser>('PUT', `${UM}/PanelUsers/${id}`, {
        fullName: input.fullName, userCode: input.userCode || null, branchCode: input.branchCode || null,
        branchName: input.branchName || null, email: input.email ?? null,
      })),
      setActive: (id, isActive) => call('PUT', `${UM}/PanelUsers/${id}/Active${qs({ isActive })}`),
      // تغییر نقش ← Identity کاربر را خارج می‌کند (معیار دسترسی ۶)
      updateAssignments: async (id, assignments) => toUser(await call<UmUser>('PUT', `${UM}/PanelUsers/${id}/Roles`, {
        roleIds: assignments.map((a) => a.roleId), companyId: companyOf(assignments),
      })),
      updateOverrides: notSupported,
      resetPassword: async (id, newPassword) => { await call('POST', `${UM}/PanelUsers/${id}/ResetPassword`, { newPassword }); },
      revokeSessions: async (id) => { await call('POST', `${UM}/PanelUsers/${id}/RevokeSessions`); },
      // نقش‌ها (Kind=0) با دامنهٔ مجاز هر نقش (Role.AllowedScopeType)
      roleLookup: async () => {
        const r = await call<UmPaged<UmRole>>('GET', `${UM}/Roles${qs({ page: 1, pageSize: MAX_PAGE })}`);
        return r.items.filter((x) => x.isActive).map((x) => ({ id: x.id, persianTitle: x.persianTitle, kind: 0 as const, allowedScopeType: toScope(x.allowedScopeType ?? 0) }));
      },
      // ماتریس Identity: ستون‌ها ردیف‌های PanelMenu (تب و سرویس)، هر نقش menuIds
      accessMatrix: async () => {
        const m = await call<UmMatrix>('GET', `${UM}/AccessMatrix`);
        return {
          permissions: m.menus.map((p) => ({ id: p.id, key: p.title, serviceName: '', kind: 1 as const, title: p.title, isActive: true })),
          roles: m.roles.map((r) => ({ roleId: r.roleId, persianTitle: r.persianTitle, kind: (r.kind === 1 ? 1 : 0) as T.RoleKind, isSystem: false, permissionIds: r.menuIds, rowVersion: '' })),
        };
      },
      // ذخیرهٔ ماتریس = ویرایش هر نقش با AccessIds جدید (PUT Roles/{id})؛ نشست کاربران آن نقش باطل می‌شود
      saveAccessMatrix: async (roles) => {
        for (const r of roles) {
          const role = await call<UmRole>('GET', `${UM}/Roles/${r.roleId}`);
          await call('PUT', `${UM}/Roles/${r.roleId}`, {
            id: r.roleId, kind: 0, persianTitle: role.persianTitle, title: role.title, description: role.description,
            isActive: role.isActive, accessIds: r.permissionIds, userNames: role.userNames ?? [],
          });
        }
        return createHttpPanelApi().users.accessMatrix();
      },
      // Identity لاگ امنیتی ندارد
      securityAudit: async (q) => ({ items: [], totalCount: 0, page: q.page ?? 1, pageSize: q.pageSize ?? 20 }),
      createRole: async (input) => {
        const id = await call<number>('POST', `${UM}/Roles`, {
          kind: 0, persianTitle: input.persianTitle, title: input.title, description: input.description ?? null, isActive: true, accessIds: input.permissionIds, userNames: [],
          allowedScopeType: input.allowedScopeType,
        });
        return { id, persianTitle: input.persianTitle, kind: 0, allowedScopeType: input.allowedScopeType };
      },
    },
    basicInfo: {
      schemes: () => call('GET', `${FAC}/BasicInfo/Schemes`),
      get: (id) => call('GET', `${FAC}/BasicInfo/${id}`),
      update: (id, input) => call('PUT', `${FAC}/BasicInfo/${id}`, input),
      plans: (id) => call('GET', `${FAC}/BasicInfo/${id}/Plans`),
      // مسیرهای قدیمی POST/DELETE BasicInfo/Reasons حذف شده‌اند (404)؛ فهرست‌ها زیر طرح‌اند
      reasons: (type, schemeId = 1) => call('GET', `${FAC}/BasicInfo/Schemes/${schemeId}/Reasons${qs({ type })}`),
      createReason: (type, title, schemeId = 1) => call('POST', `${FAC}/BasicInfo/Schemes/${schemeId}/Reasons`, { type, title }),
      deleteReason: (id, schemeId = 1) => call('DELETE', `${FAC}/BasicInfo/Schemes/${schemeId}/Reasons/${id}`),
    },
    companies: {
      search: (q) => call('GET', `${FAC}/Companies${qs(q)}`),
      lookup: (term) => call('GET', `${FAC}/Companies/Lookup${qs({ term })}`),
      get: (id) => call('GET', `${FAC}/Companies/${id}`),
      create: ({ agreementFile, ...rest }) => call('POST', `${FAC}/Companies`, form({ ...rest, agreementFile })),
      update: (id, { agreementFile, ...rest }) => call('PUT', `${FAC}/Companies/${id}`, form({ ...rest, agreementFile })),
      agreementFile: (id) => download(`${FAC}/Companies/${id}/AgreementFile`),
      downloadDocument: (id, docId) => download(`${FAC}/Companies/${id}/Balances/Documents/${docId}`),
      cancel: (id, { letterFile, ...rest }) => call('POST', `${FAC}/Companies/${id}/Cancel`, form({ ...rest, letterFile })),
      remove: (id, description) => call('DELETE', `${FAC}/Companies/${id}`, { description }),
      balances: (id) => call('GET', `${FAC}/Companies/${id}/Balances`),
      saveBalances: (id, months, rowVersion) => call('PUT', `${FAC}/Companies/${id}/Balances`, { months, rowVersion }),
      documents: (id, month) => call('GET', `${FAC}/Companies/${id}/Balances/Documents${qs({ month })}`),
      uploadDocuments: (id, { files, ...rest }) => call('POST', `${FAC}/Companies/${id}/Balances/Documents`, form({ ...rest, files })),
      deleteDocument: (id, docId) => call('DELETE', `${FAC}/Companies/${id}/Balances/Documents/${docId}`),
    },
    personnel: {
      search: ({ companyId, ...q }) => call('GET', `${FAC}/Companies/${companyId}/Personnel${qs({ pageSize: MAX_PAGE, ...q })}`),
      get: (id) => call('GET', `${FAC}/Personnel/${id}`),
      create: (companyId, input) => call('POST', `${FAC}/Companies/${companyId}/Personnel`, input),
      update: (id, input) => call('PUT', `${FAC}/Personnel/${id}`, input),
      remove: (id, description, file) => call('POST', `${FAC}/Personnel/${id}/Delete`, form({ description, file })),
      importTemplate: () => download(`${FAC}/Personnel/Import/Template`),
      import: (companyId, file) => call('POST', `${FAC}/Companies/${companyId}/Personnel/Import`, form({ file })),
      decide: (input) => call('POST', `${FAC}/Personnel/Decisions`, input),
    },
    loans: {
      credit: (companyId, baseDate) => call('GET', `${FAC}/Companies/${companyId}/Credit${qs({ baseDate })}`),
      preview: (companyId, input) => call('POST', `${FAC}/Companies/${companyId}/LoanRequests/Preview`, input),
      create: (companyId, input) => call('POST', `${FAC}/Companies/${companyId}/LoanRequests`, input),
      search: (q) => call('GET', `${FAC}/LoanRequests${qs({ pageSize: MAX_PAGE, ...q } as Query)}`),
      addMember: (batchId, item) => call('POST', `${FAC}/LoanBatches/${batchId}/Members`, { item }),
      removeMember: (batchId, requestId) => call('DELETE', `${FAC}/LoanBatches/${batchId}/Members/${requestId}`),
      cancel: (id, reasonId, description) => call('POST', `${FAC}/LoanRequests/${id}/Cancel`, { reasonId, description }),
    },
    approvals: {
      managerQueue: (q) => call('GET', `${FAC}/ManagerApprovals${qs({ pageSize: MAX_PAGE, ...q })}`),
      managerDecide: (input) => call('POST', `${FAC}/ManagerApprovals/Decisions`, input),
      creditQueue: (q) => call('GET', `${FAC}/CreditApprovals${qs({ pageSize: MAX_PAGE, ...q })}`),
      creditDecide: ({ attachment, ...rest }) => call('POST', `${FAC}/CreditApprovals/Decisions`, form({ ...rest, attachment })),
      digitalQueue: (q) => call('GET', `${FAC}/DigitalApprovals${qs({ pageSize: MAX_PAGE, ...q })}`),
      digitalDecide: ({ attachment, ...rest }) => call('POST', `${FAC}/DigitalApprovals/Decisions`, form({ ...rest, attachment })),
      setPostStage: (id, stage, reasonId, description) => call('PUT', `${FAC}/CreditApprovals/${id}/PostApprovalStage`, { stage, reasonId, description }),
      pendingCounts: () => call('GET', `${FAC}/Approvals/PendingCounts`),
    },
    dashboard: {
      get: (q) => call('GET', `${FAC}/Dashboard${qs(q)}`),
      export: (report) => download(`${FAC}/Dashboard/Exports/${report}`),
    },
    changeLogs: {
      search: (q) => call('GET', `${FAC}/ChangeLogs${qs(q)}`),
      restore: (id, description) => call('POST', `${FAC}/ChangeLogs/${id}/Restore`, { description }),
      export: (q) => download(`${FAC}/ChangeLogs/Export${qs(q)}`),
    },
  };
}
