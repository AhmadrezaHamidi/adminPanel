/** قواعد اعتبارسنجی سمت کاربر — هم‌متن با پیام‌های سرور تا کاربر یک پیام را دو جور نبیند. */
export type FieldErrors = Record<string, string | null | undefined>;

const persian = /^[؀-ۿ‌\s]+$/;

export const required = (v: unknown, message: string) =>
  v == null || (typeof v === 'string' && !v.trim()) ? message : null;

export const v = {
  fullName: (s: string) => (persian.test(s.trim()) && s.trim().length >= 3 && s.trim().length <= 60 ? null : 'نام و نام خانوادگی: ۳ تا ۶۰ حرف فارسی.'),
  nationalCode: (s: string) => (/^\d{10}$/.test(s) ? null : 'کد ملی باید ۱۰ رقم باشد.'),
  mobile: (s: string) => (/^09\d{9}$/.test(s) ? null : 'شماره موبایل باید ۱۱ رقم و با ۰۹ شروع شود.'),
  personnelCode: (s: string) => (/^[a-zA-Z0-9\-_]{1,20}$/.test(s) ? null : 'کد پرسنلی نامعتبر است.'),
  companyName: (s: string) => (/^[؀-ۿ‌\s0-9۰-۹]{3,100}$/.test(s.trim()) ? null : 'نام شرکت: ۳ تا ۱۰۰ حرف فارسی.'),
  companyNationalId: (s: string) => (/^\d{11}$/.test(s) ? null : 'شناسهٔ ملی شرکت باید ۱۱ رقم باشد.'),
  accountNumber: (s: string) => (/^\d{8,24}$/.test(s) ? null : 'شمارهٔ حساب باید ۸ تا ۲۴ رقم باشد.'),
  minText: (s: string, min: number, message: string) => (s.trim().length >= min ? null : message),
  range: (n: number, min: number, max: number, message: string) => (Number.isInteger(n) && n >= min && n <= max ? null : message),
};

/** فقط پیام‌های خطا (بدون فیلدهای معتبر)، به ترتیب فیلدها. */
export const errorMessages = (errors: FieldErrors) => Object.values(errors).filter((m): m is string => !!m);
