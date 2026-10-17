import { fmt, isoToJalali, jalaliToIso, numberToWords, parseAmount, tomanWords } from './format';

describe('قالب‌بندی فارسی (معیار: عدد به حروف و تومان، جداکنندهٔ سه‌رقمی)', () => {
  it.each([
    [0, 'صفر'], [12, 'دوازده'], [105, 'صد و پنج'], [2_500_000, 'دو میلیون و پانصد هزار'], [1_000_001, 'یک میلیون و یک'],
  ])('%d ← %s', (n, words) => expect(numberToWords(n)).toBe(words));

  it('ریال به تومان به حروف و جداکنندهٔ فارسی', () => {
    expect(tomanWords(100_000_000)).toBe('ده میلیون تومان');
    expect(fmt(1234567)).toBe('۱,۲۳۴,۵۶۷');
  });

  it('ورودی مبلغ با ارقام فارسی و جداکننده', () => {
    expect(parseAmount('۱۲,۰۰۰')).toBe(12000);
    expect(parseAmount('')).toBeNull();
  });

  it('تاریخ شمسی رفت و برگشت', () => {
    expect(isoToJalali('2026-10-12')).toBe('۱۴۰۵/۰۷/۲۰');
    expect(jalaliToIso('۱۴۰۵/۰۷/۲۰')).toBe('2026-10-12');
    expect(jalaliToIso('1403/12/30')).toBe('2025-03-20');
    expect(jalaliToIso('1405/13/01')).toBeNull();
  });
});
