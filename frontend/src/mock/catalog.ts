// کاتالوگ مجوزها و ماتریس پیش‌فرض نقش‌ها — همان Database/04 و 05.

export interface CatalogEntry { key: string; service: 'Admin' | 'Facility'; group: string; title: string; kind: 1 | 2 }

const A = (key: string, title: string, kind: 1 | 2): CatalogEntry => ({ key, service: 'Admin', group: 'مدیریت کاربران', title, kind });
const F = (group: string) => (key: string, title: string, kind: 1 | 2): CatalogEntry => ({ key, service: 'Facility', group, title, kind });

const base = F('اطلاعات پایه طرح');
const co = F('مدیریت شرکت‌ها');
const pe = F('پرسنل شرکت');
const lo = F('تخصیص وام');
const ma = F('تأیید مدیر شرکت');
const ca = F('تأیید اعتبارات');
const da = F('داشبورد مدیریتی');
const au = F('گزارش تغییرات');

export const CATALOG: CatalogEntry[] = [
  base('facility.basic-info.view', 'مشاهده', 1),
  base('facility.basic-info.edit', 'ویرایش اطلاعات پایه', 2),
  co('facility.companies.view', 'مشاهده', 1),
  co('facility.companies.create', 'ثبت شرکت', 2),
  co('facility.companies.edit', 'ویرایش شرکت', 2),
  co('facility.companies.delete', 'حذف شرکت', 2),
  co('facility.companies.balance.edit', 'ثبت میانگین موجودی', 2),
  co('facility.companies.documents.view', 'مشاهدهٔ مستندات', 1),
  co('facility.companies.documents.upload', 'الصاق مستند', 2),
  co('facility.companies.documents.delete', 'حذف مستند', 2),
  co('facility.companies.contract.cancel', 'لغو قرارداد', 2),
  pe('facility.personnel.view', 'مشاهده', 1),
  pe('facility.personnel.create', 'افزودن پرسنل', 2),
  pe('facility.personnel.edit', 'ویرایش پرسنل', 2),
  pe('facility.personnel.delete', 'حذف پرسنل', 2),
  pe('facility.personnel.upload', 'بارگذاری گروهی', 2),
  pe('facility.personnel.approve', 'تأیید/رد افراد', 2),
  lo('facility.loans.view', 'مشاهده', 1),
  lo('facility.loans.credit.view', 'مشاهدهٔ اعتبار طرح‌ها', 1),
  lo('facility.loans.create', 'ثبت درخواست وام', 2),
  lo('facility.loans.members.edit', 'افزودن/حذف فرد', 2),
  lo('facility.loans.cancel', 'لغو درخواست', 2),
  ma('facility.manager-approval.view', 'مشاهده', 1),
  ma('facility.manager-approval.approve', 'تأیید', 2),
  ma('facility.manager-approval.reject', 'رد', 2),
  ca('facility.credit-approval.view', 'مشاهده', 1),
  ca('facility.credit-approval.approve', 'تأیید', 2),
  ca('facility.credit-approval.reject', 'رد', 2),
  ca('facility.credit-approval.stage', 'تغییر مرحله پس از تأیید', 2),
  ca('facility.digital-approval.decide', 'تأیید شعبهٔ دیجیتال', 2),
  da('facility.dashboard.view', 'مشاهده', 1),
  da('facility.dashboard.export', 'خروجی اکسل', 2),
  au('facility.audit.view', 'مشاهده', 1),
  au('facility.audit.export', 'خروجی اکسل', 2),
  au('facility.audit.restore', 'بازگردانی', 2),
  A('admin.permissions.read', 'مشاهدهٔ دسترسی‌ها', 1),
  A('admin.permissions.write', 'ویرایش دسترسی‌ها', 2),
  A('admin.roles.read', 'مشاهدهٔ نقش‌ها', 1),
  A('admin.roles.write', 'تعریف و ویرایش نقش', 2),
  A('admin.groups.read', 'مشاهدهٔ گروه‌ها', 1),
  A('admin.groups.write', 'تعریف و ویرایش گروه', 2),
  A('admin.users.read', 'مشاهدهٔ کاربران', 1),
  A('admin.users.write', 'ثبت/ویرایش/غیرفعال‌سازی کاربر', 2),
  A('admin.users.assign', 'انتساب نقش و دسترسی', 2),
  A('admin.users.reset-password', 'بازنشانی رمز', 2),
  A('admin.users.revoke-sessions', 'خروج اجباری', 2),
  A('admin.audit.read', 'لاگ امنیتی', 1),
];

export type SystemRole = 'admin' | 'digital_branch' | 'branch_user' | 'company_manager' | 'company_hr';

/** ماتریس پیش‌فرض ۰۵ (A, D, B, M, H) + کلیدهای Admin از ۰۴. */
const M: Record<string, [0 | 1, 0 | 1, 0 | 1, 0 | 1, 0 | 1]> = {
  'facility.basic-info.view': [1, 0, 0, 0, 0],
  'facility.basic-info.edit': [1, 0, 0, 0, 0],
  'facility.companies.view': [1, 1, 1, 0, 0],
  'facility.companies.create': [1, 0, 1, 0, 0],
  'facility.companies.edit': [1, 0, 1, 0, 0],
  'facility.companies.delete': [1, 0, 0, 0, 0],
  'facility.companies.balance.edit': [1, 0, 1, 0, 0],
  'facility.companies.documents.view': [1, 1, 1, 0, 0],
  'facility.companies.documents.upload': [1, 0, 1, 0, 0],
  'facility.companies.documents.delete': [1, 0, 0, 0, 0],
  'facility.companies.contract.cancel': [1, 0, 1, 0, 0],
  'facility.personnel.view': [1, 1, 0, 1, 1],
  'facility.personnel.create': [1, 0, 0, 1, 1],
  'facility.personnel.edit': [1, 0, 0, 1, 1],
  'facility.personnel.delete': [1, 0, 0, 1, 1],
  'facility.personnel.upload': [1, 0, 0, 1, 1],
  'facility.personnel.approve': [1, 0, 0, 1, 0],
  'facility.loans.view': [1, 1, 1, 1, 1],
  'facility.loans.credit.view': [1, 1, 1, 1, 1],
  'facility.loans.create': [1, 0, 0, 1, 1],
  'facility.loans.members.edit': [1, 0, 0, 1, 1],
  'facility.loans.cancel': [1, 0, 0, 1, 0],
  'facility.manager-approval.view': [1, 1, 0, 1, 0],
  'facility.manager-approval.approve': [1, 0, 0, 1, 0],
  'facility.manager-approval.reject': [1, 0, 0, 1, 0],
  'facility.credit-approval.view': [1, 1, 1, 0, 0],
  'facility.credit-approval.approve': [1, 0, 1, 0, 0],
  'facility.credit-approval.reject': [1, 0, 1, 0, 0],
  'facility.credit-approval.stage': [1, 0, 1, 0, 0],
  'facility.digital-approval.decide': [1, 1, 0, 0, 0], // Q9
  'facility.dashboard.view': [1, 1, 1, 1, 0],
  'facility.dashboard.export': [1, 1, 1, 1, 0],
  'facility.audit.view': [1, 1, 1, 1, 0],
  'facility.audit.export': [1, 1, 1, 1, 0],
  'facility.audit.restore': [1, 0, 0, 0, 0],
};

const ORDER: SystemRole[] = ['admin', 'digital_branch', 'branch_user', 'company_manager', 'company_hr'];

export function defaultKeys(role: SystemRole): string[] {
  const i = ORDER.indexOf(role);
  const facility = Object.entries(M).filter(([, v]) => v[i] === 1).map(([k]) => k);
  const admin = CATALOG.filter((c) => c.service === 'Admin').map((c) => c.key);
  if (role === 'admin') return [...facility, ...admin];
  if (role === 'digital_branch') return [...facility, ...admin.filter((k) => k.endsWith('.read'))]; // US-C4: فقط مشاهده
  return facility;
}

/** تب‌های پنل و کلید دیدن هر کدام (همان @menuMap فایل ۰۵). */
export const TABS = [
  { id: 1, title: 'اطلاعات پایه طرح', url: '/basic-info', key: 'facility.basic-info.view' },
  { id: 2, title: 'مدیریت شرکت‌ها', url: '/companies', key: 'facility.companies.view' },
  { id: 3, title: 'پرسنل شرکت', url: '/personnel', key: 'facility.personnel.view' },
  { id: 4, title: 'تخصیص وام', url: '/loans', key: 'facility.loans.view' },
  { id: 5, title: 'تأیید مدیر شرکت', url: '/manager-approval', key: 'facility.manager-approval.view' },
  { id: 6, title: 'تأیید اعتبارات', url: '/credit-approval', key: 'facility.credit-approval.view' },
  { id: 10, title: 'تأیید شعبهٔ دیجیتال', url: '/digital-approval', key: 'facility.digital-approval.decide' },
  { id: 7, title: 'داشبورد مدیریتی', url: '/dashboard', key: 'facility.dashboard.view' },
  { id: 8, title: 'مدیریت کاربران', url: '/users', key: 'admin.users.read' },
  { id: 9, title: 'گزارش تغییرات', url: '/change-log', key: 'facility.audit.view' },
] as const;
