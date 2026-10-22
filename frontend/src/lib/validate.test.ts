import { errorMessages, required, v } from './validate';

describe('اعتبارسنجی فرم‌ها (هم‌متن با سرور)', () => {
  it('کد ملی، موبایل و شناسهٔ ملی شرکت', () => {
    expect(v.nationalCode('0012345678')).toBeNull();
    expect(v.nationalCode('123')).toBe('کد ملی باید ۱۰ رقم باشد.');
    expect(v.mobile('09121234567')).toBeNull();
    expect(v.mobile('0912000')).toContain('موبایل');
    expect(v.companyNationalId('40404040404')).toBeNull();
    expect(v.companyNationalId('4040')).toContain('۱۱ رقم');
  });

  it('نام فارسی و حداقل طول متن', () => {
    expect(v.fullName('کامران صادقی')).toBeNull();
    expect(v.fullName('Ali')).not.toBeNull();
    expect(v.minText('کوتاه', 5, 'خطا')).toBeNull();
    expect(v.minText(' کو ', 5, 'خطا')).toBe('خطا');
  });

  it('الزامی و فهرست پیام‌ها', () => {
    expect(required('', 'الزامی')).toBe('الزامی');
    expect(required(null, 'الزامی')).toBe('الزامی');
    expect(required(3, 'الزامی')).toBeNull();
    expect(errorMessages({ a: null, b: 'یک', c: undefined, d: 'دو' })).toEqual(['یک', 'دو']);
  });
});
