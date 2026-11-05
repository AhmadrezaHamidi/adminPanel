import type * as T from '../api/types';
import type { Grant } from '../auth/permissions';
import { CATALOG, defaultKeys, type SystemRole } from './catalog';
import { jalaliMonth, toJalali, fromJalali } from '../lib/format';

// ─── مدل دادهٔ بک‌اند شبیه‌سازی‌شده ───

export interface MRole { id: number; title: SystemRole | string; persianTitle: string; allowedScopeType: T.ScopeType; isSystem: boolean; permissionKeys: string[]; rowVersion: number }
export interface MAssignment { roleId: number; scopeType: T.ScopeType; scopeId: string | null }
export interface MOverride { permissionKey: string; effect: T.Effect; scopeType: T.ScopeType; scopeId: string | null }
export interface MUser {
  id: number; userName: string; password: string; fullName: string; userCode: string; branchCode: string; branchName: string;
  isActive: boolean; createdAt: string; lastLoginAt: string | null; permissionVersion: number; rowVersion: number;
  assignments: MAssignment[]; overrides: MOverride[];
}
export interface MCompany {
  id: number; schemeId: number; name: string; nationalId: string; agreementNumber: string; accountNumber: string;
  contractDate: string; accountOpeningDate: string; salaryFromSepah: boolean; planIds: number[]; branchCode: string;
  agreementFileName: string | null; registrar: T.Registrar; createdAt: string; status: T.CompanyStatus;
  cancellation: T.Cancellation | null; deletedAt: string | null; balances: Record<string, number>; balancesRowVersion: number; rowVersion: number;
}
export interface MDocument { id: number; companyId: number; month: string | null; documentTypeId: number; description: string | null; fileName: string; size: number; uploadedAt: string; uploadedBy: string }
export interface MPersonnel {
  id: number; companyId: number; priority: number; fullName: string; nationalCode: string; mobile: string; personnelCode: string; hireDate: string;
  status: T.PersonnelStatus; rejectReason: string | null; createdAt: string; decidedAt: string | null; registrar: T.Registrar; history: T.PersonnelHistory[]; rowVersion: number;
}
export interface MLoan {
  id: number; batchId: number; companyId: number; personnelId: number; planId: number; amount: number; paymentOrder: number;
  createdAt: string; decidedAt: string | null; status: T.LoanStatus; postStage: T.PostStage | null; description: string | null; documentCount: number;
  registrar: T.Registrar;
}
export interface MLog { id: number; at: string; user: T.Registrar; category: T.ChangeLogCategory; action: string; details: string; before: string | null; after: string | null; companyId: number | null; branchCode: string | null; restore?: { kind: 'balances' | 'personnel-delete'; payload: unknown }; restoredAt: string | null }
export interface MAudit { id: number; at: string; action: string; actorName: string | null; targetType: string; targetId: string | null; before: string | null; after: string | null }

export interface MockState {
  today: string; // ISO — «امروز» سرور؛ تست‌ها عوضش می‌کنند
  seq: number;
  basicInfo: T.BasicInfo;
  basicInfoVersion: number;
  reasons: T.Reason[];
  roles: MRole[];
  users: MUser[];
  companies: MCompany[];
  documents: MDocument[];
  personnel: MPersonnel[];
  loans: MLoan[];
  logs: MLog[];
  audit: MAudit[];
  captchas: Record<string, string>;
  sessions: Record<string, { userId: number; version: number }>;
}

export const SCHEME = { id: 1, code: 'NEGIN', title: 'نگین میثاق', isActive: true };

// ─── کمک‌کارهای تاریخ ───

export function addMonthsIso(iso: string, months: number): string {
  const d = new Date(iso + 'T00:00:00Z');
  d.setUTCMonth(d.getUTCMonth() + months);
  return d.toISOString().slice(0, 10);
}

/** n ماه شمسی جلو/عقب با حفظ روز شمسی (حداکثر ۲۹ تا در همهٔ ماه‌ها معتبر باشد). */
export function jalaliAddMonths(iso: string, n: number, day?: number): string {
  const [y, m, d] = iso.split('-').map(Number);
  const [jy, jm, jd] = toJalali(y, m, d);
  const idx = jy * 12 + (jm - 1) + n;
  const [gy, gm, gd] = fromJalali(Math.floor(idx / 12), (idx % 12) + 1, Math.min(day ?? jd, 29));
  return `${gy}-${String(gm).padStart(2, '0')}-${String(gd).padStart(2, '0')}`;
}

export function jalaliDay(iso: string): number {
  const [y, m, d] = iso.split('-').map(Number);
  return toJalali(y, m, d)[2];
}

/** ۱۲ ماه شمسی سال جاری قرارداد از ماه انعقاد. */
export function contractMonths(contractDateIso: string): string[] {
  const [y, m, d] = contractDateIso.split('-').map(Number);
  const [jy, jm] = toJalali(y, m, d);
  return Array.from({ length: 12 }, (_, i) => {
    const mm = ((jm - 1 + i) % 12) + 1;
    const yy = jy + Math.floor((jm - 1 + i) / 12);
    return `${yy}/${String(mm).padStart(2, '0')}`;
  });
}

export function jalaliMonthStartIso(month: string): string {
  const [jy, jm] = month.split('/').map(Number);
  const [gy, gm, gd] = fromJalali(jy, jm, 1);
  return `${gy}-${String(gm).padStart(2, '0')}-${String(gd).padStart(2, '0')}`;
}

// ─── گرنت‌های مؤثر کاربر (مثل EffectivePermissions.Build) ───

export function grantsOf(state: MockState, user: MUser): Grant[] {
  if (!user.isActive) return [];
  const grants: Grant[] = [];
  for (const a of user.assignments) {
    const role = state.roles.find((r) => r.id === a.roleId);
    if (!role) continue;
    for (const key of role.permissionKeys) grants.push({ key, effect: 1, scopeType: a.scopeType, scopeId: a.scopeId });
  }
  // مثل سرور: «اعطا» در دامنهٔ کاربر اضافه می‌شود؛ «سلب» کلید را کامل برمی‌دارد
  const denied = new Set(user.overrides.filter((o) => o.effect === 2).map((o) => o.permissionKey.toLowerCase()));
  for (const o of user.overrides.filter((x) => x.effect === 1)) grants.push({ key: o.permissionKey, effect: 1, scopeType: o.scopeType, scopeId: o.scopeId });
  return grants.filter((g) => !denied.has(g.key.toLowerCase()));
}

// ─── Seed ───

export function createSeed(today: string): MockState {
  const now = today + 'T09:00:00.000Z';
  const roles: MRole[] = [
    { id: 1, title: 'admin', persianTitle: 'ادمین (مدیر سامانه)', allowedScopeType: 0, isSystem: true, permissionKeys: defaultKeys('admin'), rowVersion: 1 },
    { id: 2, title: 'digital_branch', persianTitle: 'شعبهٔ دیجیتال', allowedScopeType: 0, isSystem: true, permissionKeys: defaultKeys('digital_branch'), rowVersion: 1 },
    { id: 3, title: 'branch_user', persianTitle: 'کاربر شعبه', allowedScopeType: 1, isSystem: true, permissionKeys: defaultKeys('branch_user'), rowVersion: 1 },
    { id: 4, title: 'company_manager', persianTitle: 'مدیر شرکت', allowedScopeType: 2, isSystem: true, permissionKeys: defaultKeys('company_manager'), rowVersion: 1 },
    { id: 5, title: 'company_hr', persianTitle: 'منابع انسانی شرکت', allowedScopeType: 2, isSystem: true, permissionKeys: defaultKeys('company_hr'), rowVersion: 1 },
  ];

  const user = (id: number, userName: string, fullName: string, userCode: string, branchCode: string, branchName: string, roleId: number, scopeType: T.ScopeType, scopeId: string | null): MUser => ({
    id, userName, password: userName, fullName, userCode, branchCode, branchName, isActive: true, createdAt: now, lastLoginAt: null,
    permissionVersion: 1, rowVersion: 1, assignments: [{ roleId, scopeType, scopeId }], overrides: [],
  });

  const users: MUser[] = [
    user(1, 'admin', 'مدیر سامانه', '001', '150000', 'ستاد مرکزی', 1, 0, null),
    user(2, 'digital', 'کارشناس شعبهٔ دیجیتال', '002', '150001', 'شعبهٔ دیجیتال', 2, 0, null),
    user(3, 'branch', 'کارشناس شعبه بازار', '399', '150002', 'شعبه بازار تهران', 3, 1, '150002'),
    user(4, 'branch2', 'کارشناس شعبه ونک', '402', '150003', 'شعبه ونک', 3, 1, '150003'),
    user(5, 'manager', 'مدیر شرکت آلفا', '501', '150002', 'شعبه بازار تهران', 4, 2, '1'),
    user(6, 'hr.alfa', 'منابع انسانی آلفا', '502', '150002', 'شعبه بازار تهران', 5, 2, '1'),
    user(7, 'manager3', 'مدیر شرکت گاما', '503', '150003', 'شعبه ونک', 4, 2, '3'),
  ];

  const reg = (u: MUser): T.Registrar => ({ panelUserId: u.id, userName: u.fullName, userCode: u.userCode, branchName: u.branchName, branchCode: u.branchCode });

  const basicInfo: T.BasicInfo = {
    schemeId: 1, contractTypes: [1, 2], qardHasanRate: 4, murabahaRates: [5, 10, 15, 20, 23], repaymentTermsMonths: [12, 24, 36, 48, 60],
    salaryFromSepahMultiplierYes: 1.1, salaryFromSepahMultiplierNo: 1, contractDurationMonths: 12, graceMonthsAfterExpiry: 4,
    maxPlansPerCompany: 5, personnelIntroductionDelayMonths: 1, waitingPeriodDays: 0, rowVersion: '1', digitalApprovalEnabled: false,
    usableTable: [
      ...[[12, 8], [24, 6], [36, 5], [48, 4], [60, 3]].map(([t, u]) => ({ termMonths: t, contractType: 1 as const, rate: 4, usablePercent: u })),
      ...[[12, [10, 15, 25, 35, 45]], [24, [8, 10, 15, 20, 25]], [36, [6, 8, 10, 15, 20]], [48, [4, 6, 8, 10, 15]], [60, [3, 5, 6, 8, 10]]]
        .flatMap(([t, us]) => (us as number[]).map((u, i) => ({ termMonths: t as number, contractType: 2 as const, rate: [5, 10, 15, 20, 23][i], usablePercent: u }))),
    ],
  };

  const reasons: T.Reason[] = [
    ...['عدم تمدید به درخواست شرکت', 'لغو قرارداد توسط مدیریت شعب منطقه'].map((t, i) => ({ id: 1 + i, type: 1 as const, title: t, isActive: true, sortOrder: i })),
    ...['عدم کنترل سقف فردی', 'پایین بودن رتبه اعتباری'].map((t, i) => ({ id: 11 + i, type: 2 as const, title: t, isActive: true, sortOrder: i })),
    ...['رتبه اعتباری غیرمجاز', 'عدم کفایت سقف تسهیلات بر اساس اعتبارسنجی'].map((t, i) => ({ id: 21 + i, type: 3 as const, title: t, isActive: true, sortOrder: i })),
    ...['انصراف متقاضی', 'ترک خدمت'].map((t, i) => ({ id: 31 + i, type: 4 as const, title: t, isActive: true, sortOrder: i })),
    ...['اطلاعات نادرست', 'عدم احراز شرایط'].map((t, i) => ({ id: 41 + i, type: 5 as const, title: t, isActive: true, sortOrder: i })),
    ...['تصویر بنکو', 'نامه', 'گردش حساب'].map((t, i) => ({ id: 51 + i, type: 6 as const, title: t, isActive: true, sortOrder: i })),
  ];

  // شرکت‌ها: آلفا و بتا در شعبهٔ ۱۵۰۰۰۲، گاما در ۱۵۰۰۰۳. روز افتتاح آلفا = امروز ← «مجاز»؛ گاما روز دیگر ← «روز انتقال نیست».
  const contract = jalaliAddMonths(today, -3);
  const otherDay = jalaliAddMonths(today, -3, (jalaliDay(today) % 28) + 1);
  const months = contractMonths(contract);
  const company = (id: number, name: string, nid: string, branchCode: string, opening: string, u: MUser, planIds: number[], avgs: number[]): MCompany => ({
    id, schemeId: 1, name, nationalId: nid, agreementNumber: `NM-${id}0${id}`, accountNumber: `01000${id}23456789`, contractDate: contract,
    accountOpeningDate: opening, salaryFromSepah: id !== 2, planIds, branchCode, agreementFileName: 'agreement.pdf', registrar: reg(u), createdAt: contract + 'T08:00:00.000Z',
    status: 1, cancellation: null, deletedAt: null, rowVersion: 1, balancesRowVersion: 1,
    balances: Object.fromEntries(avgs.map((v, i) => [months[i], v])),
  });
  const companies = [
    company(1, 'شرکت آلفا', '10101010101', '150002', contract, users[2], [1, 6], [5_000_000_000, 6_000_000_000, 7_000_000_000]),
    company(2, 'شرکت بتا', '20202020202', '150002', contract, users[2], [1], [1_000_000_000]),
    company(3, 'شرکت گاما', '30303030303', '150003', otherDay, users[3], [1], [3_000_000_000, 3_000_000_000]),
  ];

  let pid = 100;
  const person = (companyId: number, fullName: string, code: string, status: T.PersonnelStatus, priority: number, by: MUser): MPersonnel => ({
    id: ++pid, companyId, priority, fullName, nationalCode: `00${pid}12345`.slice(0, 10), mobile: `0912${pid}0000`.slice(0, 11), personnelCode: code,
    hireDate: '2023-04-10', status, rejectReason: status === 3 ? 'اطلاعات نادرست' : null, createdAt: now, decidedAt: status === 1 ? null : now, registrar: reg(by),
    history: [{ from: null, to: 1, by: reg(by), at: now }, ...(status !== 1 ? [{ from: 1 as const, to: status, reason: status === 3 ? 'اطلاعات نادرست' : null, by: reg(users[4]), at: now }] : [])],
    rowVersion: 1,
  });
  const personnel = [
    person(1, 'علی محمدی', 'P101', 2, 1, users[5]),
    person(1, 'زهرا احمدی', 'P102', 2, 2, users[5]),
    person(1, 'رضا کریمی', 'P103', 2, 3, users[5]),
    person(1, 'مریم حسینی', 'P104', 2, 4, users[5]),
    person(1, 'حسین رضایی', 'P105', 1, 5, users[5]),
    person(1, 'نرگس موسوی', 'P106', 3, 6, users[5]),
    person(3, 'امیر نوری', 'G201', 2, 1, users[6]),
    person(3, 'سارا جعفری', 'G202', 2, 2, users[6]),
  ];

  const loans: MLoan[] = [
    { id: 1001, batchId: 501, companyId: 1, personnelId: 101, planId: 1, amount: 50_000_000, paymentOrder: 1, createdAt: now, decidedAt: null, status: 1, postStage: null, description: null, documentCount: 0, registrar: reg(users[5]) },
    { id: 1002, batchId: 502, companyId: 1, personnelId: 102, planId: 1, amount: 40_000_000, paymentOrder: 1, createdAt: now, decidedAt: now, status: 3, postStage: null, description: null, documentCount: 0, registrar: reg(users[5]) },
    { id: 1003, batchId: 503, companyId: 3, personnelId: 107, planId: 1, amount: 30_000_000, paymentOrder: 1, createdAt: now, decidedAt: now, status: 3, postStage: null, description: null, documentCount: 0, registrar: reg(users[6]) },
  ];

  return {
    today, seq: 5000, basicInfo, basicInfoVersion: 1, reasons, roles, users, companies, documents: [], personnel, loans,
    logs: [], audit: [], captchas: {}, sessions: {},
  };
}

/** شناسهٔ عددی پایدار برای هر کلید کاتالوگ (برای ماتریس). */
export const permissionId = (key: string): number => CATALOG.findIndex((c) => c.key === key) + 1;
export const permissionKeyById = (id: number): string | undefined => CATALOG[id - 1]?.key;
export const monthOf = jalaliMonth;
