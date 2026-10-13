// قالب‌بندی فارسی: ارقام، مبلغ (ریال/تومان/به حروف)، تاریخ شمسی. منطق همان نمونهٔ پنل.

const FA = '۰۱۲۳۴۵۶۷۸۹';

export const faDigits = (s: string | number): string => String(s).replace(/[0-9]/g, (d) => FA[Number(d)]);
export const latinDigits = (s: string): string => String(s ?? '').replace(/[۰-۹]/g, (d) => String(FA.indexOf(d)));

export const fmt = (n: number | null | undefined): string => faDigits(Math.round(n ?? 0).toLocaleString('en-US'));
export const toman = (rial: number): number => Math.round(rial / 10);
export const rialText = (n: number): string => `${fmt(n)} ریال (${fmt(toman(n))} تومان)`;

const ONES = ['', 'یک', 'دو', 'سه', 'چهار', 'پنج', 'شش', 'هفت', 'هشت', 'نه'];
const TEENS = ['ده', 'یازده', 'دوازده', 'سیزده', 'چهارده', 'پانزده', 'شانزده', 'هفده', 'هجده', 'نوزده'];
const TENS = ['', '', 'بیست', 'سی', 'چهل', 'پنجاه', 'شصت', 'هفتاد', 'هشتاد', 'نود'];
const HUNDREDS = ['', 'صد', 'دویست', 'سیصد', 'چهارصد', 'پانصد', 'ششصد', 'هفتصد', 'هشتصد', 'نهصد'];
const SCALES = ['', 'هزار', 'میلیون', 'میلیارد', 'تریلیون'];

function threeDigits(num: number): string {
  const parts: string[] = [];
  const h = Math.floor(num / 100);
  const rem = num % 100;
  if (h) parts.push(HUNDREDS[h]);
  if (rem >= 10 && rem < 20) parts.push(TEENS[rem - 10]);
  else {
    const t = Math.floor(rem / 10);
    const o = rem % 10;
    if (t) parts.push(TENS[t]);
    if (o) parts.push(ONES[o]);
  }
  return parts.join(' و ');
}

export function numberToWords(input: number): string {
  const num = Math.round(input);
  if (num === 0) return 'صفر';
  if (num < 0) return 'منفی ' + numberToWords(-num);
  const groups: number[] = [];
  for (let n = num; n > 0; n = Math.floor(n / 1000)) groups.push(n % 1000);
  const parts: string[] = [];
  for (let i = groups.length - 1; i >= 0; i--) {
    if (!groups[i]) continue;
    parts.push(threeDigits(groups[i]) + (SCALES[i] ? ' ' + SCALES[i] : ''));
  }
  return parts.join(' و ');
}

/** «پنج میلیون تومان» برای مبلغ ریالی (هینت زندهٔ زیر هر مبلغ). */
export const tomanWords = (rial: number): string => `${numberToWords(toman(rial))} تومان`;

/** ورودی مبلغ: «۱۲,۰۰۰» یا «12000» ← 12000؛ خالی ← null */
export function parseAmount(text: string): number | null {
  const clean = latinDigits(text).replace(/[,٬\s]/g, '');
  if (!clean) return null;
  const n = Number(clean);
  return Number.isFinite(n) ? n : null;
}

// ── تاریخ شمسی ─────────────────────────────────────────────

export function toJalali(gy: number, gm: number, gd: number): [number, number, number] {
  const gdm = [0, 31, 59, 90, 120, 151, 181, 212, 243, 273, 304, 334];
  let jy = gy <= 1600 ? 0 : 979;
  gy -= gy <= 1600 ? 621 : 1600;
  const gy2 = gm > 2 ? gy + 1 : gy;
  let days = 365 * gy + Math.floor((gy2 + 3) / 4) - Math.floor((gy2 + 99) / 100) + Math.floor((gy2 + 399) / 400) - 80 + gd + gdm[gm - 1];
  jy += 33 * Math.floor(days / 12053);
  days %= 12053;
  jy += 4 * Math.floor(days / 1461);
  days %= 1461;
  if (days > 365) {
    jy += Math.floor((days - 1) / 365);
    days = (days - 1) % 365;
  }
  const jm = days < 186 ? 1 + Math.floor(days / 31) : 7 + Math.floor((days - 186) / 30);
  const jd = 1 + (days < 186 ? days % 31 : (days - 186) % 30);
  return [jy, jm, jd];
}

export function fromJalali(jy: number, jm: number, jd: number): [number, number, number] {
  jy += 1595;
  let days = -355668 + 365 * jy + Math.floor(jy / 33) * 8 + Math.floor(((jy % 33) + 3) / 4) + jd + (jm < 7 ? (jm - 1) * 31 : (jm - 7) * 30 + 186);
  let gy = 400 * Math.floor(days / 146097);
  days %= 146097;
  if (days > 36524) {
    gy += 100 * Math.floor(--days / 36524);
    days %= 36524;
    if (days >= 365) days++;
  }
  gy += 4 * Math.floor(days / 1461);
  days %= 1461;
  if (days > 365) {
    gy += Math.floor((days - 1) / 365);
    days = (days - 1) % 365;
  }
  let gd = days + 1;
  const leap = (gy % 4 === 0 && gy % 100 !== 0) || gy % 400 === 0;
  const sal = [0, 31, leap ? 29 : 28, 31, 30, 31, 30, 31, 31, 30, 31, 30, 31];
  let gm = 0;
  for (gm = 1; gm <= 12 && gd > sal[gm]; gm++) gd -= sal[gm];
  return [gy, gm, gd];
}

const pad = (n: number) => String(n).padStart(2, '0');

/** ISO «2026-10-12» ← «۱۴۰۵/۰۷/۲۰» */
export function isoToJalali(iso: string | null | undefined): string {
  if (!iso) return '—';
  const [y, m, d] = iso.slice(0, 10).split('-').map(Number);
  const [jy, jm, jd] = toJalali(y, m, d);
  return faDigits(`${jy}/${pad(jm)}/${pad(jd)}`);
}

/** «۱۴۰۵/۰۷/۲۰» یا «1405/7/20» ← ISO؛ نامعتبر ← null */
export function jalaliToIso(text: string): string | null {
  const m = latinDigits(text).trim().match(/^(\d{4})\/(\d{1,2})\/(\d{1,2})$/);
  if (!m) return null;
  const [jy, jm, jd] = [Number(m[1]), Number(m[2]), Number(m[3])];
  if (jm < 1 || jm > 12 || jd < 1 || jd > 31) return null;
  const [gy, gm, gd] = fromJalali(jy, jm, jd);
  return `${gy}-${pad(gm)}-${pad(gd)}`;
}

export function isoDateTimeToJalali(iso: string | null | undefined): string {
  if (!iso) return '—';
  const d = new Date(iso);
  const [jy, jm, jd] = toJalali(d.getFullYear(), d.getMonth() + 1, d.getDate());
  return faDigits(`${jy}/${pad(jm)}/${pad(jd)} ${pad(d.getHours())}:${pad(d.getMinutes())}`);
}

/** ماه شمسی «۱۴۰۵/۰۷» برای ISO */
export function jalaliMonth(iso: string): string {
  const [y, m, d] = iso.slice(0, 10).split('-').map(Number);
  const [jy, jm] = toJalali(y, m, d);
  return `${jy}/${pad(jm)}`;
}
