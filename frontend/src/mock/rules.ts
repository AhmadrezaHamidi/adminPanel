import type * as T from '../api/types';
import { fmt, rialText, tomanWords } from '../lib/format';
import { contractMonths, jalaliDay, type MCompany, type MockState } from './state';
import { toJalali } from '../lib/format';

// قواعد محاسبهٔ اعتبار — همان فرمول‌های نمونهٔ پنل (planCreatedCumulative، eligibilityInfo، updateReqSuggestion).

export function plansOf(info: T.BasicInfo): T.Plan[] {
  return info.usableTable.map((u, i) => ({
    id: i + 1, contractType: u.contractType, rate: u.rate, termMonths: u.termMonths, usablePercent: u.usablePercent,
    title: `${u.contractType === 1 ? 'قرض‌الحسنه' : 'مرابحه'} ${fmt(u.rate)}٪ — ${fmt(u.termMonths)} ماهه`,
  }));
}

const NOT_ALLOCATED: T.LoanStatus[] = [2, 4, 6, 8];

export function allocated(state: MockState, companyId: number, planId?: number): number {
  return state.loans
    .filter((l) => l.companyId === companyId && (planId === undefined || l.planId === planId) && !NOT_ALLOCATED.includes(l.status))
    .reduce((s, l) => s + l.amount, 0);
}

const sumAverages = (c: MCompany) => Object.values(c.balances).filter((v) => v > 0).reduce((s, v) => s + v, 0);

function lastAverage(c: MCompany): number | null {
  const months = contractMonths(c.contractDate);
  let last: number | null = null;
  months.forEach((m) => { if ((c.balances[m] ?? 0) > 0) last = c.balances[m]; });
  return last;
}

export function companyCredit(state: MockState, c: MCompany, baseDate: string): T.CompanyCredit {
  const info = state.basicInfo;
  const plans = plansOf(info);
  const mult = c.salaryFromSepah ? info.salaryFromSepahMultiplierYes : info.salaryFromSepahMultiplierNo;
  const sumAvg = sumAverages(c);
  const share = 100 / Math.max(1, c.planIds.length);
  const rows: T.PlanCredit[] = c.planIds.map((pid) => {
    const p = plans.find((x) => x.id === pid)!;
    const created = Math.round((p.usablePercent / 100) * mult * sumAvg * (share / 100));
    const alloc = allocated(state, c.id, pid);
    return {
      planId: pid, title: p.title, contractType: p.contractType === 1 ? 'قرض‌الحسنه' : 'مرابحه', rate: p.rate, termMonths: p.termMonths,
      shareOfAverage: Math.round(sumAvg * (share / 100)), usablePercent: p.usablePercent, createdCredit: created, allocated: alloc,
      remainingThisMonth: Math.max(0, created - alloc),
    };
  });
  return {
    companyId: c.id, baseDate, banner: banner(state, c, baseDate),
    monthRemainingCredit: rows.reduce((s, r) => s + r.remainingThisMonth, 0), totalAverageBase: sumAvg, currentMonthAverage: lastAverage(c), plans: rows,
  };
}

/** بنر هوشمند بالای تب تخصیص وام (سند: «هشدارهای وضعیت واجد شرایط بودن»). */
export function banner(state: MockState, c: MCompany, baseDate: string): T.CompanyCredit['banner'] {
  if (c.status !== 1) return { status: 4, message: 'قرارداد این شرکت فعال نیست.' };
  const [ty, tm, td] = toJ(baseDate);
  const [cy, cm, cd] = toJ(c.contractDate);
  let months = (ty - cy) * 12 + (tm - cm);
  if (td < cd) months -= 1;
  if (months < state.basicInfo.personnelIntroductionDelayMonths)
    return { status: 1, message: 'شرکت هنوز به مهلت معرفی پرسنل نرسیده و مجاز به معرفی پرسنل برای وام نیست.' };
  const day = jalaliDay(c.accountOpeningDate);
  if (jalaliDay(baseDate) !== day)
    return { status: 2, message: `امروز روز مجاز انتقال اعتبار نیست. انتقال فقط در روز «${fmt(day)}» هر ماه (مطابق روز افتتاح حساب سپرده) مجاز است.`, allowedDayOfMonth: day };
  return { status: 3, message: 'شرکت مجاز به ثبت درخواست وام در این ماه است.', allowedDayOfMonth: day };
}

const toJ = (iso: string) => { const [y, m, d] = iso.split('-').map(Number); return toJalali(y, m, d); };

/** هینت‌های زنده (همان updateReqSuggestion نمونه). */
export function preview(remaining: number, mode: T.AllocationMode, amount: number | null | undefined, items: T.LoanItemInput[]): T.LoanPreview {
  const count = items.length;
  const msgs: T.LoanPreview['messages'] = [];
  const base = { selectedCount: count, remainingCredit: remaining };

  if (mode === 2) {
    const total = items.reduce((s, i) => s + (i.amount ?? 0), 0);
    if (!count) {
      msgs.push({ level: 1, text: `اعتبار قابل استفاده این طرح در این ماه: ${rialText(remaining)} (${tomanWords(remaining)})` });
      return { ...base, total: 0, isAllowed: false, messages: msgs };
    }
    if (items.some((i) => !i.amount)) {
      msgs.push({ level: 1, text: 'برای همه پرسنل انتخاب‌شده، مبلغ وام را در جدول بالا وارد کنید.' });
      return { ...base, total, isAllowed: false, messages: msgs };
    }
    if (total > remaining) {
      msgs.push({ level: 4, text: `مجموع مبالغ وارد‌شده (${rialText(total)}) بیشتر از اعتبار باقی‌مانده این طرح (${rialText(remaining)}) است.` });
      return { ...base, total, isAllowed: false, messages: msgs };
    }
    msgs.push({ level: 2, text: `مجموع مبالغ ${fmt(count)} نفر: ${rialText(total)} (${tomanWords(total)}) — مجاز است.` });
    return { ...base, total, isAllowed: true, messages: msgs };
  }

  if (!amount) {
    msgs.push({ level: 1, text: `اعتبار قابل استفاده این طرح در این ماه: ${rialText(remaining)} (${tomanWords(remaining)})` });
    return { ...base, total: 0, isAllowed: false, messages: msgs };
  }
  const max = Math.floor(remaining / amount);
  const total = amount * count;
  if (!count) {
    msgs.push({ level: 1, text: `با این مبلغ برای هر نفر (${tomanWords(amount)})، حداکثر می‌توانید به ${fmt(max)} نفر با این طرح وام بدهید. لطفاً پرسنل را انتخاب کنید.` });
    return { ...base, total: 0, isAllowed: false, maxCoverablePeople: max, messages: msgs };
  }
  if (total > remaining) {
    msgs.push({ level: 4, text: `مجموع مبلغ برای ${fmt(count)} نفر انتخاب‌شده (${rialText(total)}) بیشتر از اعتبار باقی‌مانده این طرح است. حداکثر تعداد نفراتی که با این مبلغ می‌توان پوشش داد: ${fmt(max)} نفر.` });
    return { ...base, total, isAllowed: false, maxCoverablePeople: max, suggestedMaxAmount: Math.floor(remaining / count), messages: msgs };
  }
  msgs.push({ level: 2, text: `مجموع مبلغ برای ${fmt(count)} نفر: ${rialText(total)} (${tomanWords(total)}) — مجاز است. با اعتبار باقی‌مانده، حداکثر تا ${fmt(max)} نفر با این مبلغ قابل پوشش است.` });
  return { ...base, total, isAllowed: true, maxCoverablePeople: max, messages: msgs };
}

/** باقیماندهٔ اعتبار تا هر ماه (ستون دوم جدول میانگین‌ها). */
export function remainingByMonth(state: MockState, c: MCompany): Record<string, number> {
  const info = state.basicInfo;
  const plans = plansOf(info);
  const mult = c.salaryFromSepah ? info.salaryFromSepahMultiplierYes : info.salaryFromSepahMultiplierNo;
  const share = 1 / Math.max(1, c.planIds.length);
  const totalAlloc = allocated(state, c.id);
  let running = 0;
  const out: Record<string, number> = {};
  for (const m of contractMonths(c.contractDate)) {
    running += Math.max(0, c.balances[m] ?? 0);
    const created = c.planIds.reduce((s, pid) => s + ((plans.find((p) => p.id === pid)?.usablePercent ?? 0) / 100) * mult * running * share, 0);
    out[m] = Math.max(0, Math.round(created - totalAlloc));
  }
  return out;
}
