import { ApiError, type PanelApi } from './PanelApi';
import type * as T from './types';

/**
 * اتصال به سرویس‌های واقعی. Vite در حالت real مسیرها را پروکسی می‌کند:
 *   /api/admin/*    → Admin.Api         /api/facility/* → FacilityPanel.Api
 * احراز هویت با کوکی HttpOnly (credentials: include). پاسخ‌ها: { isSuccess, statusCode, message, data }.
 * ⚠ قالب پاسخ پایهٔ OmidBank را با این تطبیق بده (unwrap پایین).
 */
const ADMIN = '/api/admin';
const FAC = '/api/facility';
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

/** هدر ضد CSRF: Facility هر درخواست نوشتنی بدون آن را رد می‌کند (فرم/fetch بین‌سایتی نمی‌تواند هدر سفارشی بفرستد). */
export const CSRF_HEADER = { 'X-Panel-Csrf': '1' } as const;

export function buildInit(method: string, body?: unknown): RequestInit {
  const headers: Record<string, string> = method === 'GET' || method === 'HEAD' ? {} : { ...CSRF_HEADER };
  const init: RequestInit = { method, credentials: 'include', headers };
  if (body instanceof FormData) init.body = body;
  else if (body !== undefined) {
    init.body = JSON.stringify(body);
    headers['Content-Type'] = 'application/json';
  }
  return init;
}

async function call<R>(method: string, url: string, body?: unknown): Promise<R> {
  return unwrap<R>(await fetch(url, buildInit(method, body)));
}

async function download(url: string): Promise<T.DownloadedFile> {
  const res = await fetch(url, { credentials: 'include' });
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
      login: (input) => call('POST', `${ADMIN}/Authentication/Login`, input),
      me: () => call('GET', `${ADMIN}/Authentication/Me`),
      menu: () => call('GET', `${ADMIN}/Authentication/MainMenu`),
      logout: () => call('POST', `${ADMIN}/Authentication/Logout`),
      changePassword: (input) => call('POST', `${ADMIN}/Authentication/ChangePassword`, input),
    },
    users: {
      search: (q) => call('GET', `${ADMIN}/UserManagement/PanelUsers${qs(q)}`),
      get: (id) => call('GET', `${ADMIN}/UserManagement/PanelUsers/${id}`),
      create: (input) => call('POST', `${ADMIN}/UserManagement/PanelUsers`, input),
      update: (id, input) => call('PUT', `${ADMIN}/UserManagement/PanelUsers/${id}`, input),
      setActive: (id, isActive) => call('PUT', `${ADMIN}/UserManagement/PanelUsers/${id}/Active`, { isActive }),
      updateAssignments: (id, assignments, rowVersion) => call('PUT', `${ADMIN}/UserManagement/PanelUsers/${id}/Assignments`, { assignments, rowVersion }),
      updateOverrides: (id, overrides, rowVersion) => call('PUT', `${ADMIN}/UserManagement/PanelUsers/${id}/Permissions`, { overrides, rowVersion }),
      resetPassword: (id, newPassword) => call('POST', `${ADMIN}/UserManagement/PanelUsers/${id}/ResetPassword`, { newPassword }),
      revokeSessions: (id) => call('POST', `${ADMIN}/UserManagement/PanelUsers/${id}/RevokeSessions`),
      roleLookup: () => call('GET', `${ADMIN}/Lookups/Roles`),
      accessMatrix: () => call('GET', `${ADMIN}/UserManagement/AccessMatrix?kind=0`),
      saveAccessMatrix: (roles) => call('PUT', `${ADMIN}/UserManagement/AccessMatrix`, { roles }),
      securityAudit: (q) => call('GET', `${ADMIN}/UserManagement/SecurityAudit${qs(q)}`),
    },
    basicInfo: {
      schemes: () => call('GET', `${FAC}/BasicInfo/Schemes`),
      get: (id) => call('GET', `${FAC}/BasicInfo/${id}`),
      update: (id, input) => call('PUT', `${FAC}/BasicInfo/${id}`, input),
      plans: (id) => call('GET', `${FAC}/BasicInfo/${id}/Plans`),
      reasons: (type) => call('GET', `${FAC}/BasicInfo/Reasons${qs({ type })}`),
      createReason: (type, title) => call('POST', `${FAC}/BasicInfo/Reasons`, { type, title }),
      deleteReason: (id) => call('DELETE', `${FAC}/BasicInfo/Reasons/${id}`),
    },
    companies: {
      search: (q) => call('GET', `${FAC}/Companies${qs(q)}`),
      lookup: (term) => call('GET', `${FAC}/Companies/Lookup${qs({ term })}`),
      get: (id) => call('GET', `${FAC}/Companies/${id}`),
      create: ({ agreementFile, ...rest }) => call('POST', `${FAC}/Companies`, form({ ...rest, agreementFile })),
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
