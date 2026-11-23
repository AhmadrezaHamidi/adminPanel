import { ApiError, type PanelApi } from '../api/PanelApi';
import type * as T from '../api/types';
import { can, hasAnywhere, type Grant } from '../auth/permissions';
import { CATALOG, TABS } from './catalog';
import { allocated, companyCredit, plansOf, preview, remainingByMonth } from './rules';
import {
  SCHEME, contractMonths, createSeed, grantsOf, permissionId, permissionKeyById,
  type MCompany, type MLoan, type MLog, type MockState, type MPersonnel, type MUser,
} from './state';
import { jalaliMonth, jalaliToIso } from '../lib/format';

/**
 * بک‌اند شبیه‌سازی‌شده داخل مرورگر با همان قواعد سرور:
 *   - نشست با نسخهٔ دسترسی؛ تغییر دسترسی ← درخواست بعدی 401 (معیار پذیرش ۶)
 *   - کلید مجوز + دامنهٔ شعبه/شرکت برای هر Endpoint (معیارهای ۴ و ۵)
 *   - جریان وام: ثبت ← تأیید مدیر شرکت ← تأیید اعتبارات ← مرحلهٔ پس از تأیید
 * کاربران نمونه (رمز = نام کاربری): admin، digital، branch، branch2، manager، hr.alfa، manager3. کپچا: کد نمایش‌داده‌شده.
 */
export interface MockBackend {
  api: PanelApi;
  state: MockState;
  /** کد کپچای آخرین درخواست (برای تست‌ها). */
  lastCaptcha(): string | null;
  /** تاریخ «امروز» سرور (ISO). */
  setToday(iso: string): void;
}

const STORAGE_KEY = 'negin-mock-state-v1';

/** state مشترک ← دو «مرورگر» (دو نشست) روی یک بک‌اند؛ برای تست خروج اجباری بعد از تغییر دسترسی. */
export function createMockBackend(options: { today?: string; persist?: boolean; state?: MockState } = {}): MockBackend {
  const today = options.today ?? new Date().toISOString().slice(0, 10);
  let state: MockState = options.state ?? createSeed(today);
  if (options.persist) {
    try {
      const saved = localStorage.getItem(STORAGE_KEY);
      if (saved) state = { ...JSON.parse(saved), today };
    } catch { /* حالت خصوصی مرورگر */ }
  }
  let token: string | null = options.persist ? safeGet('negin-mock-token') : null;
  let lastCaptcha: string | null = null;

  const save = () => {
    if (!options.persist) return;
    try {
      localStorage.setItem(STORAGE_KEY, JSON.stringify(state));
      if (token) localStorage.setItem('negin-mock-token', token); else localStorage.removeItem('negin-mock-token');
    } catch { /* ignore */ }
  };

  const nowIso = () => state.today + 'T' + new Date().toISOString().slice(11);
  const next = () => ++state.seq;
  const fail = (status: number, message: string): never => { throw new ApiError(message, status); };

  // ── نشست و مجوز ──
  interface Ctx { user: MUser; grants: Grant[] }
  function ctx(): Ctx {
    const s = token ? state.sessions[token] : undefined;
    const user = s && state.users.find((u) => u.id === s.userId);
    if (!s || !user || !user.isActive || s.version < user.permissionVersion)
      return fail(401, 'نشست نامعتبر است؛ دوباره وارد شوید.');
    return { user, grants: grantsOf(state, user) };
  }
  function need(c: Ctx, ...keys: string[]): void {
    if (!keys.some((k) => hasAnywhere(c.grants, k))) fail(403, 'به این بخش دسترسی ندارید.');
  }
  const reg = (u: MUser): T.Registrar => ({ panelUserId: u.id, userName: u.fullName, userCode: u.userCode, branchName: u.branchName, branchCode: u.branchCode });
  const res = (c: MCompany) => ({ branchCode: c.branchCode, companyId: c.id });
  const canOn = (cx: Ctx, key: string, c: MCompany) => can(cx.grants, key, res(c));

  /** شرکت در دامنهٔ کلید؛ خارج از دامنه = «پیدا نشد» تا وجودش لو نرود. */
  function company(cx: Ctx, id: number, ...keys: string[]): MCompany {
    const c = state.companies.find((x) => x.id === id && !x.deletedAt);
    if (!c || !keys.some((k) => canOn(cx, k, c))) return fail(404, 'شرکت یافت نشد.');
    return c;
  }
  const companiesInScope = (cx: Ctx, key: string) => state.companies.filter((c) => !c.deletedAt && canOn(cx, key, c));
  const companyOf = (id: number) => state.companies.find((c) => c.id === id)!;

  function bump(userIds: number[]) {
    state.users.filter((u) => userIds.includes(u.id)).forEach((u) => { u.permissionVersion++; u.rowVersion++; });
  }

  function log(cx: Ctx, category: T.ChangeLogCategory, action: string, details: string, c: MCompany | null, before?: unknown, after?: unknown, restore?: MLog['restore']) {
    state.logs.unshift({
      id: next(), at: nowIso(), user: reg(cx.user), category, action, details,
      before: before === undefined ? null : JSON.stringify(before), after: after === undefined ? null : JSON.stringify(after),
      companyId: c?.id ?? null, branchCode: c?.branchCode ?? null, restore, restoredAt: null,
    });
  }
  function audit(cx: Ctx | null, action: string, targetType: string, targetId: string | null, before?: unknown, after?: unknown) {
    state.audit.unshift({ id: next(), at: nowIso(), action, actorName: cx?.user.fullName ?? null, targetType, targetId,
      before: before === undefined ? null : JSON.stringify(before), after: after === undefined ? null : JSON.stringify(after) });
  }

  /** مثل قرارداد سرور: PageSize بین ۱ تا ۱۰۰ ([Range(1, 100)] در FacilityPagedQuery)؛ بیشتر ← 400. */
  const page = <X,>(items: X[], p = 1, size = 20): T.Paged<X> => {
    if (size < 1 || size > 100) fail(400, 'The field PageSize must be between 1 and 100.');
    return { items: items.slice((p - 1) * size, p * size), totalCount: items.length, page: p, pageSize: size };
  };
  const done = <R,>(value: R): Promise<R> => { save(); return Promise.resolve(structuredCloneSafe(value)); };
  const run = <R,>(fn: () => R): Promise<R> => { try { return done(fn()); } catch (e) { return Promise.reject(e); } };

  // ── DTOها ──
  function userDto(u: MUser): T.PanelUserDetails {
    return {
      id: u.id, userName: u.userName, fullName: u.fullName, userCode: u.userCode, branchCode: u.branchCode, branchName: u.branchName,
      isActive: u.isActive, creationTime: u.createdAt, lastLoginAt: u.lastLoginAt, email: null, lastPermissionChangeAt: null,
      roles: u.assignments.map((a) => ({ roleId: a.roleId, roleTitle: state.roles.find((r) => r.id === a.roleId)?.persianTitle ?? '', scopeType: a.scopeType, scopeId: a.scopeId })),
      overrides: u.overrides.map((o) => ({ permissionId: permissionId(o.permissionKey), key: o.permissionKey, title: CATALOG.find((c) => c.key === o.permissionKey)?.title ?? o.permissionKey, effect: o.effect, scopeType: o.scopeType, scopeId: o.scopeId })),
      rowVersion: String(u.rowVersion),
    };
  }
  function companyItem(c: MCompany): T.CompanyListItem {
    return { id: c.id, name: c.name, nationalId: c.nationalId, agreementNumber: c.agreementNumber, contractDate: c.contractDate, planCount: c.planIds.length, registrar: c.registrar, status: c.status, branchCode: c.branchCode };
  }
  function companyDetails(c: MCompany): T.CompanyDetails {
    const plans = plansOf(state.basicInfo);
    return {
      ...companyItem(c), schemeId: c.schemeId, accountNumber: c.accountNumber, accountOpeningDate: c.accountOpeningDate,
      accountOpeningDayOfMonth: Number(c.accountOpeningDate.slice(8)), salaryFromSepah: c.salaryFromSepah,
      plans: c.planIds.map((id) => ({ planId: id, title: plans.find((p) => p.id === id)?.title ?? String(id) })),
      agreementFile: c.agreementFileName ? { id: c.id, fileName: c.agreementFileName, size: 1, uploadedAt: c.createdAt, uploadedBy: c.registrar.userName } : null,
      createdAt: c.createdAt, cancellation: c.cancellation, rowVersion: String(c.rowVersion),
    };
  }
  function personnelItem(p: MPersonnel): T.PersonnelListItem {
    const locked = state.loans.some((l) => l.personnelId === p.id && l.status !== 8);
    return { id: p.id, priority: p.priority, fullName: p.fullName, nationalCode: p.nationalCode, mobile: p.mobile, personnelCode: p.personnelCode, hireDate: p.hireDate,
      status: p.status, rejectReason: p.rejectReason, createdAt: p.createdAt, decidedAt: p.decidedAt, registrar: p.registrar, isLocked: locked };
  }
  function loanItem(l: MLoan, cx?: Ctx): T.LoanRequestListItem {
    const c = companyOf(l.companyId);
    const p = state.personnel.find((x) => x.id === l.personnelId);
    const plan = plansOf(state.basicInfo).find((x) => x.id === l.planId);
    return {
      id: l.id, batchId: l.batchId, companyId: l.companyId, companyName: c.name, branchCode: c.branchCode, personnelId: l.personnelId, personnelName: p?.fullName ?? '—', personnelCode: p?.personnelCode ?? '',
      planTitle: plan?.title ?? '', amount: l.amount, paymentOrder: l.paymentOrder, createdAt: l.createdAt, decidedAt: l.decidedAt, status: l.status, postStage: l.postStage,
      description: l.description, documentCount: l.documentCount,
      canCancel: !!cx && (l.status === 1 || l.status === 3) && canOn(cx, 'facility.loans.cancel', c),
    };
  }

  function personnelDetails(p: MPersonnel): T.PersonnelDetails {
    const { rejectReason: _r, createdAt: _c, decidedAt: _d, registrar: _g, ...rest } = personnelItem(p);
    return { ...rest, companyId: p.companyId, history: p.history, rowVersion: String(p.rowVersion) };
  }

  /** پرسنل در انتظار/ردشده فقط برای نقش‌های همان شرکت و ادمین (معیار پرسنل ۳). */
  const seesUnapproved = (cx: Ctx, c: MCompany) =>
    canOn(cx, 'facility.personnel.create', c) || canOn(cx, 'facility.personnel.approve', c) || canOn(cx, 'facility.personnel.edit', c);

  function validatePersonnel(input: T.PersonnelInput, companyId: number, exceptId?: number) {
    if (!/^[؀-ۿ‌\s]{3,60}$/.test(input.fullName.trim())) fail(400, 'نام و نام خانوادگی: ۳ تا ۶۰ حرف فارسی.');
    if (!/^\d{10}$/.test(input.nationalCode)) fail(400, 'کد ملی باید ۱۰ رقم باشد.');
    if (!/^09\d{9}$/.test(input.mobile)) fail(400, 'شماره موبایل باید ۱۱ رقم و با ۰۹ شروع شود.');
    if (!/^[a-zA-Z0-9\-_]{1,20}$/.test(input.personnelCode)) fail(400, 'کد پرسنلی نامعتبر است.');
    if (!input.hireDate || input.hireDate > state.today) fail(400, 'تاریخ استخدام نمی‌تواند در آینده باشد.');
    if (state.personnel.some((p) => p.companyId === companyId && p.id !== exceptId && p.status !== 4 && p.nationalCode === input.nationalCode))
      fail(400, 'این کد ملی قبلاً در این شرکت ثبت شده است.');
  }

  function createLoan(cx: Ctx, c: MCompany, batchId: number, planId: number, item: T.LoanItemInput, amount: number, order: number, description: string | null | undefined): MLoan {
    const p = state.personnel.find((x) => x.id === item.personnelId && x.companyId === c.id);
    if (!p || p.status !== 2) fail(400, 'فقط پرسنل تأییدشدهٔ همین شرکت قابل انتخاب است.');
    if (state.loans.some((l) => l.personnelId === item.personnelId && [1, 3, 5].includes(l.status))) fail(400, `برای «${p!.fullName}» درخواست باز وجود دارد.`);
    if (amount < 10_000_000 || amount > 4_000_000_000) fail(400, 'مبلغ وام باید بین ۱۰٬۰۰۰٬۰۰۰ و ۴٬۰۰۰٬۰۰۰٬۰۰۰ ریال باشد.');
    // مثل سرور: اگر ثبت‌کننده خودش تأییدکنندهٔ مرحلهٔ مدیر شرکت است، درخواست به صف خودش نمی‌رود (قاعدهٔ فرایندی ۱).
    const selfApproved = canOn(cx, 'facility.manager-approval.approve', c);
    const loan: MLoan = { id: next(), batchId, companyId: c.id, personnelId: p!.id, planId, amount, paymentOrder: order, createdAt: nowIso(), decidedAt: selfApproved ? nowIso() : null, status: selfApproved ? 3 : 1, postStage: null, description: description ?? null, documentCount: 0, registrar: reg(cx.user) };
    state.loans.push(loan);
    return loan;
  }

  function batchDto(batchId: number, cx: Ctx): T.LoanBatch {
    const items = state.loans.filter((l) => l.batchId === batchId);
    const first = items[0];
    return { batchId, companyId: first.companyId, planId: first.planId, mode: 1, total: items.filter((l) => l.status !== 8).reduce((s, l) => s + l.amount, 0), requests: items.map((l) => loanItem(l, cx)) };
  }

  /** تصمیم گروهی: همه در یک «تراکنش»؛ خارج از دامنه یا مرحله در Skipped. */
  function decide(cx: Ctx, stage: 'manager' | 'credit' | 'digital', input: Omit<T.DecisionInput, 'attachment'> & { attachment?: File | null }): T.DecisionResult {
    const isApprove = input.decision === 1;
    const key = stage === 'manager'
      ? (isApprove ? 'facility.manager-approval.approve' : 'facility.manager-approval.reject')
      : stage === 'credit'
        ? (isApprove ? 'facility.credit-approval.approve' : 'facility.credit-approval.reject')
        : 'facility.digital-approval.decide';
    need(cx, key);
    if (!input.requestIds.length) fail(400, 'حداقل یک درخواست انتخاب کنید.');
    // مثل سرور: در صف مدیر شرکت دلیل و توضیح رد اختیاری است.
    if (!isApprove && stage !== 'manager' && !input.reasonId) fail(400, 'برای رد، انتخاب دلیل الزامی است.');
    if (!isApprove && stage !== 'manager' && !(input.description ?? '').trim()) fail(400, 'برای رد، درج توضیحات الزامی است.');
    // مثل سرور (US-A6): تصمیم ادمین در تأیید اعتبارات و شعبهٔ دیجیتال فایل لازم دارد (توضیحات اختیاری).
    if (stage !== 'manager' && can(cx.grants, 'facility.basic-info.edit')) {
      if (!input.attachment) fail(400, 'برای تصمیم ادمین، الصاق فایل الزامی است.');
    }
    const from: T.LoanStatus = stage === 'manager' ? 1 : stage === 'credit' ? 3 : 5;
    // Q14: با روشن بودن مرحلهٔ دیجیتال، تأیید اعتبارات به «در انتظار تأیید شعبهٔ دیجیتال» می‌رود
    const to: T.LoanStatus = stage === 'manager' ? (isApprove ? 3 : 2)
      : stage === 'credit' ? (isApprove ? (state.basicInfo.digitalApprovalEnabled ? 5 : 7) : 4)
        : (isApprove ? 7 : 6);
    const skipped: T.DecisionResult['skipped'] = [];
    let processed = 0;
    for (const id of input.requestIds) {
      const l = state.loans.find((x) => x.id === id);
      if (!l || !canOn(cx, key, companyOf(l.companyId))) { skipped.push({ requestId: id, reason: 'خارج از دامنهٔ شما' }); continue; }
      if (l.status !== from) { skipped.push({ requestId: id, reason: 'در این مرحله نیست' }); continue; }
      const before = l.status;
      l.status = to;
      l.decidedAt = nowIso();
      if (!isApprove) l.description = `${state.reasons.find((r) => r.id === input.reasonId)?.title ?? ''} — ${input.description}`;
      processed++;
      log(cx, 3, isApprove ? 'تأیید درخواست' : 'رد درخواست', `${stage === 'manager' ? 'مدیر شرکت' : stage === 'credit' ? 'تأیید اعتبارات' : 'شعبهٔ دیجیتال'}: درخواست ${id}`, companyOf(l.companyId), { status: before }, { status: to });
    }
    return { processed, skipped };
  }

  const api: PanelApi = {
    // ═══════════════ احراز هویت ═══════════════
    auth: {
      captcha: () => run(() => {
        const t = `c${next()}`;
        const value = String(1000 + Math.floor(Math.random() * 9000));
        state.captchas[t] = value;
        lastCaptcha = value;
        const svg = `<svg xmlns="http://www.w3.org/2000/svg" width="120" height="40"><rect width="120" height="40" fill="#eef"/><text x="20" y="28" font-size="22" font-family="monospace" fill="#1C4A73">${value}</text></svg>`;
        return { token: t, image: `data:image/svg+xml;utf8,${encodeURIComponent(svg)}`, devValue: value };
      }),
      login: (input) => run(() => {
        const expected = state.captchas[input.captchaToken];
        delete state.captchas[input.captchaToken]; // یک‌بارمصرف
        if (!expected || expected !== input.captchaValue.trim()) fail(400, 'کد امنیتی اشتباه یا منقضی است.');
        const u = state.users.find((x) => x.userName === input.username.trim().toLowerCase());
        if (!u || u.password !== input.password || !u.isActive) {
          audit(null, 'Login.Failed', 'PanelUser', input.username);
          fail(400, 'نام کاربری یا رمز عبور اشتباه است');
        }
        token = `t${next()}`;
        state.sessions[token] = { userId: u!.id, version: u!.permissionVersion };
        u!.lastLoginAt = nowIso();
        audit({ user: u!, grants: [] }, 'Login.Succeeded', 'PanelUser', String(u!.id));
      }),
      me: () => run(() => {
        const cx = ctx();
        const allows = cx.grants.filter((g) => g.effect === 1);
        const keys = [...new Set(allows.map((g) => g.key))];
        return {
          id: cx.user.id, userName: cx.user.userName, fullName: cx.user.fullName, userCode: cx.user.userCode, branchCode: cx.user.branchCode, branchName: cx.user.branchName,
          roles: cx.user.assignments.map((a) => ({ roleId: a.roleId, persianTitle: state.roles.find((r) => r.id === a.roleId)?.persianTitle ?? '', scopeType: a.scopeType, scopeId: a.scopeId })),
          permissions: keys.filter((k) => hasAnywhere(cx.grants, k)).map((key) => ({ key, scopes: allows.filter((g) => g.key === key).map((g) => ({ scopeType: g.scopeType, scopeId: g.scopeId })) })),
          permissionVersion: cx.user.permissionVersion,
        };
      }),
      menu: () => run(() => {
        const cx = ctx();
        return TABS.filter((t) => hasAnywhere(cx.grants, t.key)).map((t) => ({ id: t.id, title: t.title, url: t.url, requiredPermission: t.key, children: [] }));
      }),
      logout: () => run(() => { if (token) delete state.sessions[token]; token = null; }),
      changePassword: (input) => run(() => {
        const cx = ctx();
        if (cx.user.password !== input.currentPassword) fail(400, 'رمز فعلی اشتباه است.');
        if (input.newPassword !== input.confirmNewPassword) fail(400, 'تکرار رمز با رمز جدید یکی نیست.');
        cx.user.password = input.newPassword;
        cx.user.permissionVersion++;
        state.sessions[token!] = { userId: cx.user.id, version: cx.user.permissionVersion };
      }),
    },

    // ═══════════════ مدیریت کاربران ═══════════════
    users: {
      fullAdmin: true,
      search: (q) => run(() => {
        const cx = ctx(); need(cx, 'admin.users.read');
        const term = q.term?.trim();
        const list = state.users.filter((u) => !term || [u.userName, u.fullName, u.userCode, u.branchName, u.branchCode].some((v) => v.includes(term)));
        return page(list.map(userDto), q.page, q.pageSize);
      }),
      get: (id) => run(() => { const cx = ctx(); need(cx, 'admin.users.read'); const u = state.users.find((x) => x.id === id) ?? fail(404, 'کاربر یافت نشد.'); return userDto(u); }),
      create: (input) => run(() => {
        const cx = ctx(); need(cx, 'admin.users.write');
        if (!/^[a-zA-Z0-9_.-]{4,30}$/.test(input.userName)) fail(400, 'نام کاربری: ۴ تا ۳۰ حرف و عدد لاتین.');
        if (state.users.some((u) => u.userName === input.userName.toLowerCase())) fail(400, 'این نام کاربری قبلاً ثبت شده است.');
        if (state.users.some((u) => u.userCode === input.userCode)) fail(400, 'این کد کاربری قبلاً ثبت شده است.');
        if (input.password.length < 8) fail(400, 'رمز عبور حداقل ۸ کاراکتر.');
        if (!input.assignments.length) fail(400, 'حداقل یک نقش انتخاب کنید.');
        for (const a of input.assignments) {
          const role = state.roles.find((r) => r.id === a.roleId) ?? fail(400, 'نقش یافت نشد.');
          if (role.allowedScopeType !== a.scope.scopeType) fail(400, `نقش «${role.persianTitle}» فقط با دامنهٔ ${['سراسری', 'شعبه', 'شرکت'][role.allowedScopeType]} قابل انتساب است.`);
          if (a.scope.scopeType !== 0 && !a.scope.scopeId) fail(400, 'شناسهٔ دامنه الزامی است.');
        }
        const u: MUser = {
          id: next(), userName: input.userName.toLowerCase(), password: input.password, fullName: input.fullName, userCode: input.userCode,
          branchCode: input.branchCode, branchName: input.branchName, isActive: true, createdAt: nowIso(), lastLoginAt: null, permissionVersion: 1, rowVersion: 1,
          assignments: input.assignments.map((a) => ({ roleId: a.roleId, scopeType: a.scope.scopeType, scopeId: a.scope.scopeId ?? null })), overrides: [],
        };
        state.users.push(u);
        audit(cx, 'User.Created', 'PanelUser', String(u.id), undefined, { userName: u.userName });
        log(cx, 4, 'تعریف کاربر', `کاربر «${u.fullName}» (${u.userName})`, null);
        return userDto(u);
      }),
      update: (id, input) => run(() => {
        const cx = ctx(); need(cx, 'admin.users.write');
        const u = state.users.find((x) => x.id === id) ?? fail(404, 'کاربر یافت نشد.');
        if (String(u.rowVersion) !== input.rowVersion) fail(400, 'این رکورد هم‌زمان توسط کاربر دیگری تغییر کرده است.');
        Object.assign(u, { fullName: input.fullName, userCode: input.userCode, branchCode: input.branchCode, branchName: input.branchName });
        u.rowVersion++;
        return userDto(u);
      }),
      setActive: (id, isActive) => run(() => {
        const cx = ctx(); need(cx, 'admin.users.write');
        if (!isActive && id === cx.user.id) fail(400, 'نمی‌توانید حساب خودتان را غیرفعال کنید.');
        const u = state.users.find((x) => x.id === id) ?? fail(404, 'کاربر یافت نشد.');
        if (u.isActive === isActive) return;
        u.isActive = isActive;
        bump([u.id]);
        audit(cx, isActive ? 'PanelUser.Activated' : 'PanelUser.Deactivated', 'PanelUser', String(id));
        log(cx, 4, isActive ? 'فعال‌سازی کاربر' : 'غیرفعال‌سازی کاربر', u.fullName, null);
      }),
      updateAssignments: (id, assignments, rowVersion) => run(() => {
        const cx = ctx(); need(cx, 'admin.users.write');
        const u = state.users.find((x) => x.id === id) ?? fail(404, 'کاربر یافت نشد.');
        if (String(u.rowVersion) !== rowVersion) fail(400, 'این رکورد هم‌زمان توسط کاربر دیگری تغییر کرده است.');
        u.assignments = assignments.map((a) => ({ roleId: a.roleId, scopeType: a.scope.scopeType, scopeId: a.scope.scopeId ?? null }));
        bump([u.id]);
        return userDto(u);
      }),
      updateOverrides: (id, overrides, rowVersion) => run(() => {
        const cx = ctx(); need(cx, 'admin.roles.write');
        const u = state.users.find((x) => x.id === id) ?? fail(404, 'کاربر یافت نشد.');
        if (String(u.rowVersion) !== rowVersion) fail(400, 'این رکورد هم‌زمان توسط کاربر دیگری تغییر کرده است.');
        // مثل سرور: دسترسی جدا دامنه ندارد و در دامنهٔ خود کاربر (دامنهٔ نقشش) اعمال می‌شود
        const scope = u.assignments[0] ?? fail(400, 'کاربر نقشی ندارد؛ اول نقش او را تعیین کنید.');
        u.overrides = overrides.map((o) => ({ permissionKey: permissionKeyById(o.permissionId) ?? fail(400, 'مجوز یافت نشد.'), effect: o.effect, scopeType: scope.scopeType, scopeId: scope.scopeId ?? null }));
        bump([u.id]);
        audit(cx, 'User.OverridesChanged', 'PanelUser', String(id));
        log(cx, 4, 'تغییر دسترسی کاربر', u.fullName, null);
        return userDto(u);
      }),
      resetPassword: (id, newPassword) => run(() => {
        const cx = ctx(); need(cx, 'admin.users.write');
        if (id === cx.user.id) fail(400, 'برای تغییر رمز خودتان از «تغییر رمز» استفاده کنید.');
        const u = state.users.find((x) => x.id === id) ?? fail(404, 'کاربر یافت نشد.');
        u.password = newPassword;
        bump([u.id]);
      }),
      revokeSessions: (id) => run(() => { const cx = ctx(); need(cx, 'admin.users.write'); bump([id]); }),
      roleLookup: () => run(() => {
        const cx = ctx(); need(cx, 'admin.users.write', 'admin.roles.write');
        return state.roles.map((r) => ({ id: r.id, persianTitle: r.persianTitle, kind: 0 as const, allowedScopeType: r.allowedScopeType }));
      }),
      accessMatrix: () => run(() => {
        const cx = ctx(); need(cx, 'admin.roles.read');
        return {
          roles: state.roles.map((r) => ({ roleId: r.id, persianTitle: r.persianTitle, kind: 0 as const, isSystem: r.isSystem, permissionIds: r.permissionKeys.map(permissionId), rowVersion: String(r.rowVersion) })),
          permissions: CATALOG.map((c, i) => ({ id: i + 1, key: c.key, serviceName: c.service, parentId: null, kind: c.kind, title: `${c.group} — ${c.title}`, description: null, isActive: true })),
        };
      }),
      saveAccessMatrix: (roles) => run(() => {
        const cx = ctx(); need(cx, 'admin.roles.write');
        // اول اعتبارسنجی همه، بعد اعمال (همه یا هیچ)
        const plan = roles.map((input) => {
          const role = state.roles.find((r) => r.id === input.roleId) ?? fail(404, 'نقش یافت نشد.');
          if (String(role.rowVersion) !== input.rowVersion) fail(400, `«${role.persianTitle}»: این رکورد هم‌زمان توسط کاربر دیگری تغییر کرده است.`);
          const keys = input.permissionIds.map((id) => permissionKeyById(id) ?? fail(400, 'مجوز یافت نشد.'));
          const added = keys.filter((k) => !role.permissionKeys.includes(k));
          const notOwned = added.find((k) => !hasAnywhere(cx.grants, k));
          if (notOwned) fail(400, `«${role.persianTitle}»: شما مجوز «${notOwned}» را ندارید و نمی‌توانید آن را به نقش بدهید.`);
          if (role.isSystem && role.permissionKeys.includes('admin.roles.write') && !keys.includes('admin.roles.write')
            && !state.roles.some((r) => r.id !== role.id && r.permissionKeys.includes('admin.roles.write')))
            fail(400, `«${role.persianTitle}»: این تغییر آخرین مدیر دارای مجوز «اعطا/سلب دسترسی» را حذف می‌کند و مجاز نیست.`);
          return { role, keys };
        });
        for (const { role, keys } of plan) {
          const changed = keys.length !== role.permissionKeys.length || keys.some((k) => !role.permissionKeys.includes(k));
          if (!changed) continue;
          audit(cx, 'Role.PermissionsChanged', 'Role', String(role.id), role.permissionKeys, keys);
          log(cx, 4, 'تغییر دسترسی نقش', role.persianTitle, null);
          role.permissionKeys = keys;
          role.rowVersion++;
          bump(state.users.filter((u) => u.assignments.some((a) => a.roleId === role.id)).map((u) => u.id));
        }
        return undefined as unknown as T.AccessMatrix;
      }).then(() => api.users.accessMatrix()),
      securityAudit: (q) => run(() => {
        const cx = ctx(); need(cx, 'admin.audit.read');
        const term = q.term?.trim();
        return page(state.audit.filter((a) => !term || a.action.includes(term) || (a.actorName ?? '').includes(term)), q.page, q.pageSize);
      }),
      createRole: (input) => run(() => {
        const cx = ctx(); need(cx, 'admin.roles.write');
        if (!/^[a-zA-Z0-9_.-]{2,100}$/.test(input.title)) fail(400, 'نام لاتین نقش: فقط حروف و اعداد لاتین، _ . -');
        if (input.persianTitle.trim().length < 2) fail(400, 'نام فارسی نقش الزامی است.');
        if (state.roles.some((r) => r.title === input.title)) fail(409, 'نقشی با این نام وجود دارد.');
        const keys = input.permissionIds.map((id) => permissionKeyById(id) ?? fail(400, 'مجوز یافت نشد.'));
        const notOwned = keys.find((k) => !hasAnywhere(cx.grants, k));
        if (notOwned) fail(400, `شما مجوز «${notOwned}» را ندارید و نمی‌توانید آن را به نقش بدهید.`);
        const role = { id: next(), title: input.title, persianTitle: input.persianTitle.trim(), allowedScopeType: input.allowedScopeType, isSystem: false, permissionKeys: keys, rowVersion: 1 };
        state.roles.push(role);
        audit(cx, 'Role.Created', 'Role', String(role.id), undefined, { title: role.title });
        log(cx, 4, 'تعریف نقش', role.persianTitle, null);
        return { id: role.id, persianTitle: role.persianTitle, kind: 0 as const, allowedScopeType: role.allowedScopeType };
      }),
    },

    // ═══════════════ اطلاعات پایه ═══════════════
    basicInfo: {
      schemes: () => run(() => { const cx = ctx(); need(cx, 'facility.basic-info.view', 'facility.companies.view', 'facility.loans.credit.view'); return [SCHEME]; }),
      get: () => run(() => { const cx = ctx(); need(cx, 'facility.basic-info.view', 'facility.companies.create', 'facility.companies.edit', 'facility.loans.credit.view'); return { ...state.basicInfo, rowVersion: String(state.basicInfoVersion) }; }),
      update: (_id, input) => run(() => {
        const cx = ctx(); need(cx, 'facility.basic-info.edit');
        if (input.rowVersion !== String(state.basicInfoVersion)) fail(400, 'اطلاعات پایه هم‌زمان توسط کاربر دیگری تغییر کرده است.');
        if (input.maxPlansPerCompany < 1 || input.maxPlansPerCompany > 10) fail(400, 'حداکثر تعداد طرح: ۱ تا ۱۰.');
        if (input.repaymentTermsMonths.some((t) => t % 3 !== 0 || t < 3 || t > 60)) fail(400, 'مدت‌های بازپرداخت باید مضرب ۳ و بین ۳ تا ۶۰ ماه باشد.');
        const before = state.basicInfo;
        state.basicInfo = { ...input, schemeId: 1, rowVersion: '' };
        state.basicInfoVersion++;
        log(cx, 1, 'ویرایش اطلاعات پایه', 'تنظیمات طرح نگین میثاق', null, { maxPlans: before.maxPlansPerCompany, qard: before.qardHasanRate }, { maxPlans: input.maxPlansPerCompany, qard: input.qardHasanRate });
        return { ...state.basicInfo, rowVersion: String(state.basicInfoVersion) };
      }),
      plans: () => run(() => { const cx = ctx(); need(cx, 'facility.basic-info.view', 'facility.companies.view', 'facility.loans.credit.view'); return plansOf(state.basicInfo); }),
      reasons: (type) => run(() => { ctx(); return state.reasons.filter((r) => r.type === type && r.isActive); }),
      createReason: (type, title) => run(() => {
        const cx = ctx(); need(cx, 'facility.basic-info.edit');
        if (title.trim().length < 3) fail(400, 'دلیل حداقل ۳ حرف.');
        const r: T.Reason = { id: next(), type, title: title.trim(), isActive: true, sortOrder: 99 };
        state.reasons.push(r);
        return r;
      }),
      deleteReason: (id) => run(() => { const cx = ctx(); need(cx, 'facility.basic-info.edit'); const r = state.reasons.find((x) => x.id === id); if (r) r.isActive = false; }),
    },

    // ═══════════════ شرکت‌ها ═══════════════
    companies: {
      search: (q) => run(() => {
        const cx = ctx(); need(cx, 'facility.companies.view');
        const scoped = companiesInScope(cx, 'facility.companies.view');
        const term = q.term?.trim();
        const list = scoped.filter((c) => (!term || c.name.includes(term) || c.nationalId.includes(term) || c.agreementNumber.includes(term)) && (!q.status || c.status === q.status));
        return { page: page(list.map(companyItem), q.page, q.pageSize), activeCount: scoped.filter((c) => c.status === 1).length, registeredCount: scoped.length };
      }),
      lookup: (term) => run(() => {
        const cx = ctx();
        const keys = ['facility.companies.view', 'facility.personnel.view', 'facility.loans.view', 'facility.manager-approval.view', 'facility.credit-approval.view'];
        need(cx, ...keys);
        return state.companies
          .filter((c) => !c.deletedAt && c.status === 1 && keys.some((k) => canOn(cx, k, c)) && (!term || c.name.includes(term)))
          .map((c) => ({ id: String(c.id), title: c.name }));
      }),
      get: (id) => run(() => { const cx = ctx(); need(cx, 'facility.companies.view'); return companyDetails(company(cx, id, 'facility.companies.view')); }),
      create: (input) => run(() => {
        const cx = ctx(); need(cx, 'facility.companies.create');
        // ادمین (دامنهٔ سراسری) می‌تواند شعبه را تعیین کند؛ کاربر شعبه همیشه شعبهٔ خودش
        const isGlobal = can(cx.grants, 'facility.companies.create', {});
        const branchCode = (isGlobal && input.branchCode) || cx.user.branchCode;
        if (!can(cx.grants, 'facility.companies.create', { branchCode })) fail(403, 'فقط برای شعبهٔ خودتان می‌توانید شرکت ثبت کنید.');
        if (!/^[؀-ۿ‌\s0-9۰-۹]{3,100}$/.test(input.name.trim())) fail(400, 'نام شرکت: ۳ تا ۱۰۰ حرف فارسی.');
        if (!/^\d{11}$/.test(input.nationalId)) fail(400, 'شناسهٔ ملی شرکت باید ۱۱ رقم باشد.');
        if (!/^\d{8,24}$/.test(input.accountNumber)) fail(400, 'شمارهٔ حساب باید ۸ تا ۲۴ رقم باشد.');
        if (!input.planIds.length) fail(400, 'حداقل یک طرح باید انتخاب شود.');
        if (input.planIds.length > state.basicInfo.maxPlansPerCompany) fail(400, `حداکثر ${state.basicInfo.maxPlansPerCompany} طرح قابل انتخاب است.`);
        if (state.companies.some((c) => !c.deletedAt && c.nationalId === input.nationalId)) fail(400, 'شرکتی با این شناسهٔ ملی ثبت شده است.');
        const c: MCompany = {
          id: next(), schemeId: input.schemeId, name: input.name.trim(), nationalId: input.nationalId, agreementNumber: input.agreementNumber, accountNumber: input.accountNumber,
          contractDate: input.contractDate, accountOpeningDate: input.accountOpeningDate, salaryFromSepah: input.salaryFromSepah, planIds: input.planIds, branchCode,
          agreementFileName: input.agreementFile?.name ?? null, registrar: reg(cx.user), createdAt: nowIso(), status: 1, cancellation: null, deletedAt: null, balances: {}, balancesRowVersion: 1, rowVersion: 1,
        };
        state.companies.push(c);
        log(cx, 1, 'ثبت شرکت', `ثبت شرکت جدید: ${c.name}`, c);
        return companyDetails(c);
      }),
      update: (id, input) => run(() => {
        const cx = ctx(); need(cx, 'facility.companies.edit');
        const c = company(cx, id, 'facility.companies.edit');
        if (String(c.rowVersion) !== input.rowVersion) fail(409, 'این شرکت هم‌زمان توسط کاربر دیگری تغییر کرده است.');
        if (!/^[؀-ۿ‌\s0-9۰-۹]{3,100}$/.test(input.name.trim())) fail(400, 'نام شرکت: ۳ تا ۱۰۰ حرف فارسی.');
        if (!/^\d{8,24}$/.test(input.accountNumber)) fail(400, 'شمارهٔ حساب باید ۸ تا ۲۴ رقم باشد.');
        if (!input.planIds.length) fail(400, 'حداقل یک طرح باید انتخاب شود.');
        if (input.planIds.length > state.basicInfo.maxPlansPerCompany) fail(400, `حداکثر ${state.basicInfo.maxPlansPerCompany} طرح قابل انتخاب است.`);
        const removed = c.planIds.filter((p) => !input.planIds.includes(p));
        if (state.loans.some((l) => l.companyId === id && removed.includes(l.planId) && ![2, 4, 6, 8].includes(l.status)))
          fail(400, 'طرحی که درخواست وام فعال دارد را نمی‌توان از تفاهم‌نامه حذف کرد.');
        const before = { name: c.name, accountNumber: c.accountNumber, planIds: c.planIds };
        Object.assign(c, { name: input.name.trim(), agreementNumber: input.agreementNumber, accountNumber: input.accountNumber, contractDate: input.contractDate,
          accountOpeningDate: input.accountOpeningDate, salaryFromSepah: input.salaryFromSepah, planIds: input.planIds });
        if (input.agreementFile) c.agreementFileName = input.agreementFile.name;
        c.rowVersion++;
        log(cx, 1, 'ویرایش شرکت', c.name, c, before, { name: c.name, accountNumber: c.accountNumber, planIds: c.planIds });
        return companyDetails(c);
      }),
      agreementFile: (id) => run(() => {
        const cx = ctx(); need(cx, 'facility.companies.view');
        const c = company(cx, id, 'facility.companies.view');
        if (!c.agreementFileName) fail(404, 'فایل تفاهم‌نامه ثبت نشده است.');
        return { fileName: c.agreementFileName!, contentType: 'application/pdf', content: new Blob(['%PDF-1.4'], { type: 'application/pdf' }) };
      }),
      downloadDocument: (id, docId) => run(() => {
        const cx = ctx(); need(cx, 'facility.companies.documents.view');
        company(cx, id, 'facility.companies.documents.view');
        const d = state.documents.find((x) => x.id === docId && x.companyId === id) ?? fail(404, 'مستند یافت نشد.');
        return { fileName: d.fileName, contentType: 'application/octet-stream', content: new Blob(['x'], { type: 'application/octet-stream' }) };
      }),
      cancel: (id, input) => run(() => {
        const cx = ctx(); need(cx, 'facility.companies.contract.cancel');
        const c = company(cx, id, 'facility.companies.view');
        if (!canOn(cx, 'facility.companies.contract.cancel', c)) fail(403, 'به لغو قرارداد این شرکت دسترسی ندارید.');
        if (c.status !== 1) fail(400, 'قرارداد این شرکت فعال نیست.');
        const reason = state.reasons.find((r) => r.id === input.reasonId && r.type === 1) ?? fail(400, 'انتخاب دلیل لغو الزامی است.');
        if (!input.description || input.description.trim().length < 5) fail(400, 'درج دلیل (حداقل ۵ حرف) الزامی است.');
        if (!input.letterFile) fail(400, 'الصاق فایل نامه الزامی است.');
        if (!input.cancelDate || input.cancelDate > state.today) fail(400, 'تاریخ لغو نمی‌تواند در آینده باشد.');
        c.status = 2;
        c.cancellation = { cancelDate: input.cancelDate, reason: reason.title, description: input.description, file: { id: next(), fileName: input.letterFile!.name, size: input.letterFile!.size, uploadedAt: nowIso(), uploadedBy: cx.user.fullName }, cancelledBy: reg(cx.user), cancelledAt: nowIso() };
        log(cx, 1, 'لغو قرارداد', `لغو قرارداد شرکت: ${c.name} — ${reason.title}`, c, { status: 1 }, { status: 2 });
        return companyDetails(c);
      }),
      remove: (id, description) => run(() => {
        const cx = ctx(); need(cx, 'facility.companies.delete');
        const c = company(cx, id, 'facility.companies.delete');
        if (state.loans.some((l) => l.companyId === id && l.status === 7)) fail(400, 'شرکتی که درخواست تأییدشده دارد حذف نمی‌شود.');
        if (state.loans.some((l) => l.companyId === id && [1, 3, 5].includes(l.status))) fail(400, 'این شرکت درخواست وام در جریان تأیید دارد؛ ابتدا آن درخواست‌ها را لغو یا تعیین وضعیت کنید.');
        c.deletedAt = nowIso(); c.status = 4;
        log(cx, 1, 'حذف شرکت', `${c.name} — ${description}`, c);
      }),
      balances: (id) => run(() => {
        const cx = ctx(); need(cx, 'facility.companies.view');
        const c = company(cx, id, 'facility.companies.view');
        const remaining = remainingByMonth(state, c);
        return {
          companyId: id, rowVersion: String(c.balancesRowVersion),
          months: contractMonths(c.contractDate).map((m) => {
            const docs = state.documents.filter((d) => d.companyId === id && d.month === m).length;
            // اعتبار مصرف‌شده: درخواست‌های ردنشده/لغونشدهٔ ثبت‌شده در همین ماه (ماک: تاریخ ثبت به‌جای تاریخ مبنا)
            const usedCredit = state.loans.filter((l) => l.companyId === id && ![2, 4, 6, 8].includes(l.status) && jalaliMonth(l.createdAt) === m)
              .reduce((sum, l) => sum + l.amount, 0);
            return { month: m, averageBalance: c.balances[m] ?? null, remainingCredit: c.balances[m] ? remaining[m] : null, documentCount: docs, hasDocuments: docs > 0, usedCredit };
          }),
        };
      }),
      saveBalances: (id, months, rowVersion) => run(() => {
        const cx = ctx(); need(cx, 'facility.companies.balance.edit');
        const c = company(cx, id, 'facility.companies.view');
        if (!canOn(cx, 'facility.companies.balance.edit', c)) fail(403, 'فقط کاربر شعبهٔ همین شرکت و ادمین می‌توانند میانگین ثبت کنند.');
        if (String(c.balancesRowVersion) !== rowVersion) fail(400, 'میانگین‌ها هم‌زمان توسط کاربر دیگری تغییر کرده است.');
        const valid = contractMonths(c.contractDate);
        const before = { ...c.balances };
        for (const m of months) {
          if (!valid.includes(m.month)) fail(400, `ماه ${m.month} در سال جاری قرارداد نیست.`);
          if (m.averageBalance !== null && (m.averageBalance < 1 || m.averageBalance > 999_999_999_999_999)) fail(400, 'مبلغ باید بین ۱ ریال و ۱۵ رقم باشد.');
        }
        for (const m of months) { if (m.averageBalance === null) delete c.balances[m.month]; else c.balances[m.month] = m.averageBalance; }
        c.balancesRowVersion++;
        const changed = months.filter((m) => (before[m.month] ?? null) !== m.averageBalance);
        if (changed.length)
          log(cx, 1, 'ثبت میانگین موجودی', `${c.name}: ` + changed.map((m) => `${m.month}: ${before[m.month] ?? '—'} ← ${m.averageBalance ?? '—'}`).join('، '), c, before, { ...c.balances }, { kind: 'balances', payload: { companyId: c.id, balances: before } });
        return undefined;
      }).then(() => api.companies.balances(id)),
      documents: (id, month) => run(() => {
        const cx = ctx(); need(cx, 'facility.companies.documents.view');
        company(cx, id, 'facility.companies.documents.view');
        return state.documents.filter((d) => d.companyId === id && (!month || d.month === month)).map((d) => ({
          id: d.id, month: d.month, documentType: state.reasons.find((r) => r.id === d.documentTypeId)?.title ?? '', description: d.description,
          file: { id: d.id, fileName: d.fileName, size: d.size, uploadedAt: d.uploadedAt, uploadedBy: d.uploadedBy },
        }));
      }),
      uploadDocuments: (id, input) => run(() => {
        const cx = ctx(); need(cx, 'facility.companies.documents.upload');
        const c = company(cx, id, 'facility.companies.view');
        if (!canOn(cx, 'facility.companies.documents.upload', c)) fail(403, 'به الصاق مستند برای این شرکت دسترسی ندارید.');
        if (!input.files.length) fail(400, 'حداقل یک فایل انتخاب کنید.');
        const allowed = ['.pdf', '.doc', '.docx', '.xls', '.xlsx', '.zip', '.jpg', '.png'];
        for (const f of input.files) {
          if (!allowed.some((e) => f.name.toLowerCase().endsWith(e))) fail(400, `فرمت «${f.name}» مجاز نیست. مجاز: PDF، تصویر، Word، Excel، ZIP`);
          if (f.size > 5 * 1024 * 1024) fail(400, `حجم «${f.name}» بیشتر از ۵ مگابایت است.`);
        }
        for (const f of input.files)
          state.documents.push({ id: next(), companyId: id, month: input.month ?? null, documentTypeId: input.documentTypeId, description: input.description ?? null, fileName: f.name, size: f.size, uploadedAt: nowIso(), uploadedBy: cx.user.fullName });
        log(cx, 1, 'الصاق مستند', `${c.name}: ${input.files.map((f) => f.name).join('، ')}`, c);
        return undefined;
      }).then(() => api.companies.documents(id, input.month)),
      deleteDocument: (id, docId) => run(() => {
        const cx = ctx(); need(cx, 'facility.companies.documents.delete');
        const c = company(cx, id, 'facility.companies.documents.delete');
        state.documents = state.documents.filter((d) => !(d.id === docId && d.companyId === id));
        log(cx, 1, 'حذف مستند', `${c.name}: مستند ${docId}`, c);
      }),
    },

    // ═══════════════ پرسنل ═══════════════
    personnel: {
      search: (q) => run(() => {
        const cx = ctx(); need(cx, 'facility.personnel.view', 'facility.loans.create');
        const c = company(cx, q.companyId, 'facility.personnel.view', 'facility.loans.create');
        const term = q.term?.trim();
        const all = seesUnapproved(cx, c);
        const list = state.personnel
          .filter((p) => p.companyId === c.id && p.status !== 4 && (all || p.status === 2))
          .filter((p) => !q.status || p.status === q.status)
          .filter((p) => !term || [p.fullName, p.nationalCode, p.mobile, p.personnelCode].some((v) => v.includes(term)))
          .filter((p) => (!q.hireDateFrom || p.hireDate >= q.hireDateFrom) && (!q.hireDateTo || p.hireDate <= q.hireDateTo))
          .filter((p) => !q.onlyAvailableForLoan || (p.status === 2 && !state.loans.some((l) => l.personnelId === p.id && [1, 3, 5].includes(l.status))))
          .sort((a, b) => a.priority - b.priority);
        return page(list.map(personnelItem), q.page ?? 1, q.pageSize ?? 100);
      }),
      get: (id) => run(() => {
        const cx = ctx(); need(cx, 'facility.personnel.view');
        const p = state.personnel.find((x) => x.id === id && x.status !== 4) ?? fail(404, 'پرسنل یافت نشد.');
        const c = company(cx, p.companyId, 'facility.personnel.view');
        if (p.status !== 2 && !seesUnapproved(cx, c)) fail(404, 'پرسنل یافت نشد.');
        return personnelDetails(p);
      }),
      create: (companyId, input) => run(() => {
        const cx = ctx(); need(cx, 'facility.personnel.create');
        const c = company(cx, companyId, 'facility.personnel.create');
        validatePersonnel(input, c.id);
        const p: MPersonnel = { id: next(), companyId, ...input, status: 1, rejectReason: null, createdAt: nowIso(), decidedAt: null, registrar: reg(cx.user), history: [{ from: null, to: 1, by: reg(cx.user), at: nowIso() }], rowVersion: 1 };
        state.personnel.push(p);
        log(cx, 2, 'معرفی پرسنل', `${p.fullName} (${c.name})`, c);
        return personnelDetails(p);
      }),
      update: (id, input) => run(() => {
        const cx = ctx(); need(cx, 'facility.personnel.edit');
        const p = state.personnel.find((x) => x.id === id && x.status !== 4) ?? fail(404, 'پرسنل یافت نشد.');
        const c = company(cx, p.companyId, 'facility.personnel.edit');
        if (String(p.rowVersion) !== input.rowVersion) fail(400, 'این رکورد هم‌زمان توسط کاربر دیگری تغییر کرده است.');
        if (personnelItem(p).isLocked) fail(400, 'این فرد در درخواست وام استفاده شده و ویرایش او ممکن نیست.');
        if (p.status === 2) fail(400, 'فرد تأییدشده قابل ویرایش نیست.');
        validatePersonnel(input, c.id, p.id);
        const before = { ...p };
        Object.assign(p, { fullName: input.fullName, nationalCode: input.nationalCode, mobile: input.mobile, personnelCode: input.personnelCode, hireDate: input.hireDate, priority: input.priority });
        if (p.status === 3) {
          p.history.push({ from: 3, to: 1, description: 'اصلاح و ارسال دوباره', by: reg(cx.user), at: nowIso() });
          p.status = 1; p.rejectReason = null; p.decidedAt = null;
        }
        p.rowVersion++;
        log(cx, 2, 'ویرایش پرسنل', p.fullName, c, { fullName: before.fullName, mobile: before.mobile }, { fullName: p.fullName, mobile: p.mobile });
        return personnelDetails(p);
      }),
      remove: (id, description, file) => run(() => {
        const cx = ctx(); need(cx, 'facility.personnel.delete');
        const p = state.personnel.find((x) => x.id === id && x.status !== 4) ?? fail(404, 'پرسنل یافت نشد.');
        const c = company(cx, p.companyId, 'facility.personnel.delete');
        if (personnelItem(p).isLocked) fail(400, 'این فرد در درخواست وام استفاده شده و حذف او ممکن نیست.');
        if (!description || description.trim().length < 5) fail(400, 'درج توضیحات حذف الزامی است.');
        if (!file) fail(400, 'الصاق فایل حذف الزامی است.');
        const prev = p.status;
        p.status = 4;
        log(cx, 2, 'حذف پرسنل', `${p.fullName} — ${description}`, c, { status: prev }, { status: 4 }, { kind: 'personnel-delete', payload: { id: p.id, status: prev } });
      }),
      importTemplate: () => run(() => {
        ctx();
        const csv = '﻿نام و نام خانوادگی,کد ملی,موبایل,کد پرسنلی,تاریخ استخدام,اولویت تخصیص\nعلی محمدی,0012345678,09121234567,101,1403/02/15,1\n';
        return { fileName: 'personnel-sample.csv', contentType: 'text/csv', content: new Blob([csv], { type: 'text/csv' }) };
      }),
      import: async (companyId, file) => {
        const text = await readText(file);
        return run(() => {
          const cx = ctx(); need(cx, 'facility.personnel.upload');
          const c = company(cx, companyId, 'facility.personnel.upload');
          if (!/\.(csv|xlsx|xls)$/i.test(file.name)) fail(400, 'فرمت فایل باید xlsx، xls یا csv باشد.');
          const rows = text.replace(/^﻿/, '').split(/\r?\n/).slice(1).filter((l) => l.trim());
          const errors: T.PersonnelImportResult['errors'] = [];
          let accepted = 0;
          rows.forEach((line, i) => {
            const [fullName, nationalCode, mobile, personnelCode, hire, priority] = line.split(',').map((x) => x.trim());
            const iso = jalaliToIso(hire ?? '') ?? hire;
            try {
              const input = { fullName, nationalCode, mobile, personnelCode, hireDate: iso, priority: Number(priority) || 1 };
              validatePersonnel(input, c.id);
              state.personnel.push({ id: next(), companyId, ...input, status: 1, rejectReason: null, createdAt: nowIso(), decidedAt: null, registrar: reg(cx.user), history: [{ from: null, to: 1, by: reg(cx.user), at: nowIso() }], rowVersion: 1 });
              accepted++;
            } catch (e) {
              errors.push({ row: i + 2, column: '', message: (e as Error).message });
            }
          });
          log(cx, 2, 'بارگذاری گروهی پرسنل', `${c.name}: ${accepted} نفر`, c);
          return { batchId: next(), totalRows: rows.length, accepted, rejected: errors.length, errors };
        });
      },
      decide: (input) => run(() => {
        const cx = ctx(); need(cx, 'facility.personnel.approve');
        let processed = 0;
        for (const id of input.personnelIds) {
          const p = state.personnel.find((x) => x.id === id);
          if (!p || p.status !== 1 || !canOn(cx, 'facility.personnel.approve', companyOf(p.companyId))) continue;
          const to: T.PersonnelStatus = input.decision === 1 ? 2 : 3;
          const reason = state.reasons.find((r) => r.id === input.reasonId)?.title ?? null;
          p.history.push({ from: 1, to, reason, description: input.description ?? null, by: reg(cx.user), at: nowIso() });
          p.status = to; p.decidedAt = nowIso(); p.rejectReason = to === 3 ? reason ?? input.description ?? null : null;
          processed++;
          log(cx, 2, to === 2 ? 'تأیید پرسنل' : 'رد پرسنل', p.fullName, companyOf(p.companyId));
        }
        return processed;
      }),
    },

    // ═══════════════ وام ═══════════════
    loans: {
      credit: (companyId, baseDate) => run(() => {
        const cx = ctx(); need(cx, 'facility.loans.credit.view');
        const c = company(cx, companyId, 'facility.loans.credit.view');
        return companyCredit(state, c, baseDate ?? state.today);
      }),
      preview: (companyId, input) => run(() => {
        const cx = ctx(); need(cx, 'facility.loans.create');
        const c = company(cx, companyId, 'facility.loans.create');
        const plan = companyCredit(state, c, input.baseDate ?? state.today).plans.find((p) => p.planId === input.planId) ?? fail(400, 'طرح انتخاب‌شده در تفاهم‌نامهٔ این شرکت نیست.');
        return preview(plan.remainingThisMonth, input.mode, input.amount, input.items);
      }),
      create: (companyId, input) => run(() => {
        const cx = ctx(); need(cx, 'facility.loans.create');
        const c = company(cx, companyId, 'facility.loans.create');
        if (input.baseDate > state.today || input.baseDate < jalaliMonthAgo(state.today)) fail(400, 'تاریخ مبنا فقط در بازهٔ یک ماه گذشته مجاز است.');
        const credit = companyCredit(state, c, input.baseDate);
        if (credit.banner.status !== 3) fail(400, credit.banner.message);
        const plan = credit.plans.find((p) => p.planId === input.planId) ?? fail(400, 'ابتدا یکی از طرح‌های تفاهم‌نامه را انتخاب کنید.');
        if (!input.items.length) fail(400, 'حداقل یک نفر انتخاب کنید.');
        const amounts = input.items.map((i) => (input.mode === 1 ? input.amount ?? 0 : i.amount ?? 0));
        if (amounts.some((a) => !a)) fail(400, 'مبلغ وام برای همهٔ افراد انتخاب‌شده الزامی است.');
        const total = amounts.reduce((s, a) => s + a, 0);
        if (total > plan.remainingThisMonth) fail(400, `مجموع مبالغ (${total.toLocaleString()} ریال) بیشتر از اعتبار باقی‌ماندهٔ طرح است.`);
        const batchId = next();
        input.items.forEach((item, i) => createLoan(cx, c, batchId, input.planId, item, amounts[i], item.paymentOrder ?? i + 1, input.description));
        log(cx, 3, 'ثبت درخواست وام', `${c.name}: ${input.items.length} نفر، مجموع ${total.toLocaleString()} ریال`, c);
        return batchDto(batchId, cx);
      }),
      search: (q) => run(() => {
        const cx = ctx(); need(cx, 'facility.loans.view');
        const list = state.loans
          .filter((l) => canOn(cx, 'facility.loans.view', companyOf(l.companyId)))
          .filter((l) => (!q.companyId || l.companyId === q.companyId) && (!q.status || l.status === q.status) && (!q.planId || l.planId === q.planId))
          .sort((a, b) => b.id - a.id);
        return page(list.map((l) => loanItem(l, cx)), q.page, q.pageSize ?? 100);
      }),
      addMember: (batchId, item) => run(() => {
        const cx = ctx(); need(cx, 'facility.loans.members.edit');
        const first = state.loans.find((l) => l.batchId === batchId) ?? fail(404, 'درخواست یافت نشد.');
        const c = company(cx, first.companyId, 'facility.loans.members.edit');
        if (!state.loans.some((l) => l.batchId === batchId && (l.status === 1 || l.status === 3))) fail(400, 'بعد از تأیید اعتبارات امکان افزودن فرد نیست.');
        const plan = companyCredit(state, c, state.today).plans.find((p) => p.planId === first.planId)!;
        const amount = item.amount ?? first.amount;
        if (amount > plan.remainingThisMonth) fail(400, 'مبلغ بیشتر از اعتبار باقی‌ماندهٔ طرح است.');
        createLoan(cx, c, batchId, first.planId, item, amount, item.paymentOrder ?? 99, null);
        log(cx, 3, 'افزودن فرد به درخواست', c.name, c);
        return batchDto(batchId, cx);
      }),
      removeMember: (batchId, requestId) => run(() => {
        const cx = ctx(); need(cx, 'facility.loans.members.edit');
        const l = state.loans.find((x) => x.id === requestId && x.batchId === batchId) ?? fail(404, 'درخواست یافت نشد.');
        const c = company(cx, l.companyId, 'facility.loans.members.edit');
        if (l.status !== 1) fail(400, 'فقط قبل از هر تصمیمی می‌توان فرد را حذف کرد.');
        l.status = 8;
        log(cx, 3, 'حذف فرد از درخواست', `درخواست ${requestId}`, c);
        return batchDto(batchId, cx);
      }),
      cancel: (id, reasonId, description) => run(() => {
        const cx = ctx(); need(cx, 'facility.loans.cancel');
        const l = state.loans.find((x) => x.id === id) ?? fail(404, 'درخواست یافت نشد.');
        const c = company(cx, l.companyId, 'facility.loans.cancel');
        if (l.status !== 1 && l.status !== 3) fail(400, 'پس از تأیید یا رد اعتبارات، لغو ممکن نیست.');
        const reason = state.reasons.find((r) => r.id === reasonId && r.type === 4) ?? fail(400, 'انتخاب دلیل لغو الزامی است.');
        if (!description || description.trim().length < 5) fail(400, 'درج توضیحات لغو الزامی است.');
        const before = l.status;
        l.status = 8; l.description = `${reason.title} — ${description}`; l.decidedAt = nowIso();
        log(cx, 3, 'لغو درخواست وام', `درخواست ${id}: ${reason.title}`, c, { status: before }, { status: 8 });
        return loanItem(l, cx);
      }),
    },

    // ═══════════════ تأییدها ═══════════════
    approvals: {
      managerQueue: (q) => run(() => {
        const cx = ctx(); need(cx, 'facility.manager-approval.view');
        const list = state.loans.filter((l) => canOn(cx, 'facility.manager-approval.view', companyOf(l.companyId)) && (!q.companyId || l.companyId === q.companyId) && l.status === (q.status ?? 1));
        return page(list.map((l) => loanItem(l, cx)), 1, 100);
      }),
      managerDecide: (input) => run(() => decide(ctx(), 'manager', input)),
      creditQueue: (q) => run(() => {
        const cx = ctx(); need(cx, 'facility.credit-approval.view');
        const statuses: T.LoanStatus[] = q.status ? [q.status] : [3, 4, 5, 7];
        const list = state.loans.filter((l) => canOn(cx, 'facility.credit-approval.view', companyOf(l.companyId)) && (!q.companyId || l.companyId === q.companyId) && statuses.includes(l.status));
        return page(list.sort((a, b) => a.status - b.status || b.id - a.id).map((l) => loanItem(l, cx)), 1, 100);
      }),
      creditDecide: (input) => run(() => decide(ctx(), 'credit', input)),
      digitalQueue: (q) => run(() => {
        const cx = ctx(); need(cx, 'facility.digital-approval.decide', 'facility.credit-approval.view');
        const key = hasAnywhere(cx.grants, 'facility.digital-approval.decide') ? 'facility.digital-approval.decide' : 'facility.credit-approval.view';
        const list = state.loans.filter((l) => canOn(cx, key, companyOf(l.companyId)) && (!q.companyId || l.companyId === q.companyId) && l.status === (q.status ?? 5));
        return page(list.map((l) => loanItem(l, cx)), 1, 100);
      }),
      digitalDecide: (input) => run(() => decide(ctx(), 'digital', input)),
      setPostStage: (requestId, stage, reasonId, description) => run(() => {
        const cx = ctx(); need(cx, 'facility.credit-approval.stage');
        const l = state.loans.find((x) => x.id === requestId) ?? fail(404, 'درخواست یافت نشد.');
        const c = companyOf(l.companyId);
        if (!canOn(cx, 'facility.credit-approval.stage', c)) fail(404, 'درخواست یافت نشد.');
        if (l.status !== 7) fail(400, 'مرحلهٔ پس از تأیید فقط برای درخواست تأییدشده است.');
        if (stage === 4 && !reasonId) fail(400, 'برای «عدم اعطای تسهیلات غیرحضوری» انتخاب دلیل الزامی است.');
        const before = l.postStage;
        l.postStage = stage;
        if (stage === 4) l.description = state.reasons.find((r) => r.id === reasonId)?.title ?? description ?? null;
        log(cx, 3, 'تغییر مرحله پس از تأیید', `درخواست ${requestId}`, c, { stage: before }, { stage });
        return loanItem(l, cx);
      }),
      pendingCounts: () => run(() => {
        const cx = ctx();
        const count = (key: string, status: T.LoanStatus) => hasAnywhere(cx.grants, key) ? state.loans.filter((l) => l.status === status && canOn(cx, key, companyOf(l.companyId))).length : null;
        return {
          managerApproval: count('facility.manager-approval.view', 1),
          creditApproval: count('facility.credit-approval.view', 3),
          personnelApproval: hasAnywhere(cx.grants, 'facility.personnel.approve') ? state.personnel.filter((p) => p.status === 1 && canOn(cx, 'facility.personnel.approve', companyOf(p.companyId))).length : null,
          digitalApproval: count('facility.digital-approval.decide', 5),
        };
      }),
    },

    // ═══════════════ داشبورد ═══════════════
    dashboard: {
      get: () => run(() => {
        const cx = ctx(); need(cx, 'facility.dashboard.view');
        const companies = state.companies.filter((c) => canOn(cx, 'facility.dashboard.view', c));
        const ids = new Set(companies.map((c) => c.id));
        const loans = state.loans.filter((l) => ids.has(l.companyId) && l.status !== 8);
        const pending = loans.filter((l) => [1, 3, 5].includes(l.status));
        const plans = plansOf(state.basicInfo);
        const byBranch = hasAnywhere(cx.grants, 'facility.dashboard.view') && can(cx.grants, 'facility.dashboard.view', {});
        const groups = byBranch ? [...new Set(companies.map((c) => c.branchCode))].map((b) => ({ id: b, title: `شعبه ${b}`, list: companies.filter((c) => c.branchCode === b) })) : companies.map((c) => ({ id: String(c.id), title: c.name, list: [c] }));
        return {
          kpis: { activeCompanies: companies.filter((c) => c.status === 1).length, totalRequests: loans.length, approvedAmount: loans.filter((l) => l.status === 7).reduce((s, l) => s + l.amount, 0), pendingAmount: pending.reduce((s, l) => s + l.amount, 0) },
          requestStatus: { approved: loans.filter((l) => l.status === 7).length, pending: pending.length, rejected: loans.filter((l) => [2, 4, 6].includes(l.status)).length },
          planShare: [...new Set(loans.map((l) => l.planId))].map((pid) => ({ planId: pid, planTitle: plans.find((p) => p.id === pid)?.title ?? '', requestCount: loans.filter((l) => l.planId === pid).length })),
          creditVsAllocated: groups.map((g) => ({ groupId: g.id, groupTitle: g.title, createdCredit: g.list.reduce((s, c) => s + companyCredit(state, c, state.today).plans.reduce((x, p) => x + p.createdCredit, 0), 0), allocated: g.list.reduce((s, c) => s + allocated(state, c.id), 0) })),
          contractsByMonth: [...new Set(companies.map((c) => jalaliMonth(c.contractDate)))].map((m) => ({ month: m, companyCount: companies.filter((c) => jalaliMonth(c.contractDate) === m).length, companyNames: companies.filter((c) => jalaliMonth(c.contractDate) === m).map((c) => c.name) })),
          monthlyAllocation: companies.map((c) => ({ companyId: c.id, companyName: c.name, amountByMonth: loans.filter((l) => l.companyId === c.id).reduce<Record<string, number>>((acc, l) => { const m = jalaliMonth(l.createdAt.slice(0, 10)); acc[m] = (acc[m] ?? 0) + l.amount; return acc; }, {}) })),
          removedCompanies: companies.filter((c) => c.status === 2 || c.status === 4).map((c) => ({ companyId: c.id, companyName: c.name, removedAt: (c.deletedAt ?? c.cancellation?.cancelledAt ?? '').slice(0, 10), averageBalance: null, allocatedTotal: allocated(state, c.id), requestCount: loans.filter((l) => l.companyId === c.id).length, approvalRate: 0 })),
        };
      }),
      export: (report) => run(() => {
        const cx = ctx(); need(cx, 'facility.dashboard.export');
        const companies = state.companies.filter((c) => canOn(cx, 'facility.dashboard.view', c));
        const rows: string[][] = report === 'Companies'
          ? [['نام', 'شناسهٔ ملی', 'شعبه'], ...companies.map((c) => [c.name, c.nationalId, c.branchCode])]
          : report === 'LoanRequests'
            ? [['شرکت', 'مبلغ', 'وضعیت'], ...state.loans.filter((l) => companies.some((c) => c.id === l.companyId)).map((l) => [companyOf(l.companyId).name, String(l.amount), String(l.status)])]
            : [['گزارش'], [report]];
        const csv = '﻿' + rows.map((r) => r.join(',')).join('\n');
        return { fileName: `${report}.csv`, contentType: 'text/csv', content: new Blob([csv], { type: 'text/csv' }) };
      }),
    },

    // ═══════════════ گزارش تغییرات ═══════════════
    changeLogs: {
      search: (q) => run(() => {
        const cx = ctx(); need(cx, 'facility.audit.view');
        const global = can(cx.grants, 'facility.audit.view', {});
        const list = state.logs
          .filter((l) => (l.companyId ? canOn(cx, 'facility.audit.view', companyOf(l.companyId)) : global))
          .filter((l) => (!q.category || l.category === q.category) && (!q.companyId || l.companyId === q.companyId));
        return page(list.map(({ restore, branchCode: _b, ...l }) => ({ ...l, canRestore: false })), q.page, q.pageSize ?? 50);
      }),
      // Q16: بازگردانی فعلاً ساخته نمی‌شود — مثل بک‌اند (RestoreEnabled = false)
      restore: () => run(() => { const cx = ctx(); need(cx, 'facility.audit.restore'); return fail(400, 'بازگردانی فعلاً فعال نیست.'); }),
      export: (q) => run(() => {
        const cx = ctx(); need(cx, 'facility.audit.export');
        const global = can(cx.grants, 'facility.audit.view', {});
        const rows = state.logs
          .filter((l) => (l.companyId ? canOn(cx, 'facility.audit.view', companyOf(l.companyId)) : global) && (!q.category || l.category === q.category))
          .map((l) => [l.at, l.user.userName, l.action, l.details.replace(/,/g, '،')].join(','));
        const csv = '\uFEFFزمان,کاربر,عملیات,جزئیات\n' + rows.join('\n');
        return { fileName: 'change-log.csv', contentType: 'text/csv', content: new Blob([csv], { type: 'text/csv' }) };
      }),
    },
  };

  return {
    api,
    get state() { return state; },
    lastCaptcha: () => lastCaptcha,
    setToday: (iso) => { state.today = iso; },
  };
}

function jalaliMonthAgo(todayIso: string): string {
  const d = new Date(todayIso + 'T00:00:00Z');
  d.setUTCMonth(d.getUTCMonth() - 1);
  return d.toISOString().slice(0, 10);
}

function readText(file: File): Promise<string> {
  if (typeof file.text === 'function') return file.text();
  return new Promise((resolve, reject) => {
    const r = new FileReader();
    r.onload = () => resolve(String(r.result ?? ''));
    r.onerror = () => reject(r.error);
    r.readAsText(file);
  });
}

function safeGet(key: string): string | null {
  try { return localStorage.getItem(key); } catch { return null; }
}

/** جدا کردن خروجی از وضعیت داخلی (مثل سریال‌سازی JSON در سرور واقعی). Blob دست‌نخورده می‌ماند. */
function structuredCloneSafe<R>(value: R): R {
  if (value === undefined || value === null || typeof value !== 'object') return value;
  if (value instanceof Blob) return value;
  if ((value as unknown as { content?: unknown }).content instanceof Blob) return value;
  return JSON.parse(JSON.stringify(value)) as R;
}
