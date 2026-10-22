import { useEffect, useId, useRef, useState, type ReactNode } from 'react';
import { useApi } from '../api/ApiContext';
import type { CompanyStatus, DownloadedFile, LoanStatus, LookupItem, PersonnelStatus, Reason, ReasonType } from '../api/types';
import { useAuth } from '../auth/AuthContext';
import type { Resource } from '../auth/permissions';
import { fmt, isoToJalali, jalaliToIso, parseAmount, tomanWords, toman } from '../lib/format';
import { errorMessages, type FieldErrors } from '../lib/validate';
import { IconClose, IconInbox } from './icons';

/** فقط اگر کاربر مجوز دارد نمایش بده (دکمه‌ها برای «فقط مشاهده» مخفی‌اند، نه غیرفعال). */
export function Can({ perm, resource, children }: { perm: string; resource?: Resource; children: ReactNode }) {
  const { can } = useAuth();
  return can(perm, resource) ? <>{children}</> : null;
}

/** ویژگی‌های دسترس‌پذیری که Field به کنترل خود می‌دهد (خطا و الزامی بودن را به صفحه‌خوان می‌رساند). */
export type FieldA11y = { 'aria-invalid'?: true; 'aria-describedby'?: string; 'aria-required'?: true };

/** فیلد فرم: برچسب، کنترل، راهنما و خطای زیر فیلد. ستارهٔ «الزامی» با CSS می‌آید تا نام دسترس‌پذیر برچسب تغییر نکند. */
export function Field({ label, children, hint, error, required }: {
  label: string; children: (id: string, a11y: FieldA11y) => ReactNode; hint?: ReactNode; error?: string | null; required?: boolean;
}) {
  const id = useId();
  const hintId = hint ? `${id}-hint` : undefined;
  const errorId = error ? `${id}-error` : undefined;
  const describedBy = [errorId, hintId].filter(Boolean).join(' ') || undefined;
  const a11y: FieldA11y = { ...(error && { 'aria-invalid': true as const }), ...(describedBy && { 'aria-describedby': describedBy }), ...(required && { 'aria-required': true as const }) };
  return (
    <div className={`field${required ? ' required' : ''}${error ? ' invalid' : ''}`}>
      <label htmlFor={id}>{label}</label>
      {children(id, a11y)}
      {hint && <div id={hintId} className="hint">{hint}</div>}
      {error && <div id={errorId} className="field-error">{error}</div>}
    </div>
  );
}

export function Alert({ kind = 'error', children }: { kind?: 'error' | 'success' | 'info' | 'warning'; children: ReactNode }) {
  if (!children) return null;
  return <div role={kind === 'error' ? 'alert' : 'status'} className={`alert alert-${kind}`}>{children}</div>;
}

export function Modal({ title, onClose, children }: { title: string; onClose: () => void; children: ReactNode }) {
  const ref = useRef<HTMLDivElement>(null);
  useEffect(() => {
    const previous = document.activeElement as HTMLElement | null;
    ref.current?.focus();
    const onKey = (e: KeyboardEvent) => { if (e.key === 'Escape') onClose(); };
    window.addEventListener('keydown', onKey);
    return () => { window.removeEventListener('keydown', onKey); previous?.focus?.(); };
  }, [onClose]);
  return (
    <div className="modal-backdrop">
      <div ref={ref} tabIndex={-1} role="dialog" aria-modal="true" aria-label={title} className="modal">
        <div className="modal-head"><h3>{title}</h3><button type="button" className="icon-btn" onClick={onClose} aria-label="بستن"><IconClose size={18} /></button></div>
        {children}
      </div>
    </div>
  );
}

/** وضعیت بارگذاری (اسکلت)؛ برای صفحه‌خوان «در حال بارگذاری…» اعلام می‌شود. */
export function Loading({ label = 'در حال بارگذاری…' }: { label?: string }) {
  return (
    <div className="loading" role="status" aria-live="polite">
      <span className="skeleton line w60" /><span className="skeleton line" /><span className="skeleton line w80" /><span className="skeleton block" />
      <span className="sr-only">{label}</span>
    </div>
  );
}

/** ردیف وضعیت داخل جدول: اسکلت در بارگذاری اول، حالت خالی وقتی داده‌ای نیست؛ در غیر این صورت چیزی رندر نمی‌کند. */
export function TableStatus({ loading, empty, colSpan, title, children }: { loading: boolean; empty: boolean; colSpan: number; title: string; children?: ReactNode }) {
  if (loading) {
    return (
      <tr className="table-status">
        <td colSpan={colSpan}>
          <div role="status" aria-live="polite" className="table-skeleton">
            <span className="skeleton line" /><span className="skeleton line w80" /><span className="skeleton line w60" />
            <span className="sr-only">در حال بارگذاری…</span>
          </div>
        </td>
      </tr>
    );
  }
  if (!empty) return null;
  return <tr className="table-status"><td colSpan={colSpan}><EmptyState title={title}>{children}</EmptyState></td></tr>;
}

/** حالت خالی: پیام راهنما به‌جای فضای سفید. */
export function EmptyState({ title, children }: { title: string; children?: ReactNode }) {
  return (
    <div className="empty">
      <IconInbox size={28} />
      <strong>{title}</strong>
      {children && <span className="muted">{children}</span>}
    </div>
  );
}

export const Money = ({ value }: { value: number | null | undefined }) =>
  value == null ? <span>—</span> : <span title={tomanWords(value)}>{fmt(value)} ریال <small className="muted">({fmt(toman(value))} تومان)</small></span>;

/** مبلغ با جداکنندهٔ سه‌رقمی و نمایش زندهٔ «به حروف» (معیار: هرجا عدد ثبت می‌شود). */
export function MoneyInput({ id, value, onChange, disabled, label, a11y }: { id?: string; value: number | null; onChange: (v: number | null) => void; disabled?: boolean; label?: string; a11y?: FieldA11y }) {
  const [text, setText] = useState(value == null ? '' : value.toLocaleString('en-US'));
  useEffect(() => { setText((t) => (parseAmount(t) === value ? t : value == null ? '' : value.toLocaleString('en-US'))); }, [value]);
  return (
    <>
      <input id={id} aria-label={label} {...a11y} inputMode="numeric" dir="ltr" value={text} disabled={disabled}
        onChange={(e) => { setText(e.target.value); onChange(parseAmount(e.target.value)); }} />
      {value ? <div className="hint words">{tomanWords(value)}</div> : null}
    </>
  );
}

/** تاریخ شمسی «۱۴۰۵/۰۷/۲۰» ← ISO */
export function DateInput({ id, value, onChange, label, a11y }: { id?: string; value: string; onChange: (iso: string) => void; label?: string; a11y?: FieldA11y }) {
  const [text, setText] = useState(value ? isoToJalali(value) : '');
  // فقط وقتی مقدار از بیرون عوض شد متن را بازنویسی کن، نه وسط تایپ کاربر
  useEffect(() => { setText((t) => ((jalaliToIso(t) ?? '') === value ? t : value ? isoToJalali(value) : '')); }, [value]);
  return (
    <input id={id} aria-label={label} {...a11y} placeholder="۱۴۰۵/۰۷/۲۰" dir="ltr" value={text}
      onChange={(e) => { setText(e.target.value); const iso = jalaliToIso(e.target.value); onChange(iso ?? ''); }} />
  );
}

const PERSONNEL_STATUS: Record<PersonnelStatus, [string, string]> = {
  1: ['در انتظار تأیید مدیر شرکت', 'pending'], 2: ['تأییدشده', 'approved'], 3: ['ردشده', 'rejected'], 4: ['حذف‌شده', 'rejected'],
};
const LOAN_STATUS: Record<LoanStatus, [string, string]> = {
  1: ['در انتظار تأیید مدیر شرکت', 'pending'], 2: ['رد شده توسط مدیر شرکت', 'rejected'], 3: ['در انتظار تأیید اعتبارات', 'pending'],
  4: ['رد شده', 'rejected'], 5: ['در انتظار تأیید شعبهٔ دیجیتال', 'pending'], 6: ['رد شده توسط شعبهٔ دیجیتال', 'rejected'], 7: ['تأیید شده', 'approved'], 8: ['لغوشده', 'rejected'],
};
const COMPANY_STATUS: Record<CompanyStatus, [string, string]> = { 1: ['فعال', 'approved'], 2: ['لغوشده', 'rejected'], 3: ['منقضی', 'pending'], 4: ['حذف‌شده', 'rejected'] };

export const PersonnelChip = ({ status }: { status: PersonnelStatus }) => <span className={`chip ${PERSONNEL_STATUS[status][1]}`}><i className="dot" aria-hidden="true" />{PERSONNEL_STATUS[status][0]}</span>;
export const LoanChip = ({ status }: { status: LoanStatus }) => <span className={`chip ${LOAN_STATUS[status][1]}`}><i className="dot" aria-hidden="true" />{LOAN_STATUS[status][0]}</span>;
export const CompanyChip = ({ status }: { status: CompanyStatus }) => <span className={`chip ${COMPANY_STATUS[status][1]}`}><i className="dot" aria-hidden="true" />{COMPANY_STATUS[status][0]}</span>;
export const loanStatusText = (s: LoanStatus) => LOAN_STATUS[s][0];

/** «انتخاب شرکت» — فقط شرکت‌های دامنهٔ کاربر؛ اگر یکی است خودکار و قفل (نقش شرکت). */
export function CompanyPicker({ value, onChange, allowAll }: { value: number | null; onChange: (id: number | null) => void; allowAll?: boolean }) {
  const api = useApi();
  const [items, setItems] = useState<LookupItem[]>([]);
  useEffect(() => {
    api.companies.lookup().then((list) => {
      setItems(list);
      if (!allowAll && list.length === 1 && value == null) onChange(Number(list[0].id));
    }).catch(() => setItems([]));
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [api]);
  const locked = !allowAll && items.length === 1;
  return (
    <Field label="انتخاب شرکت">
      {(id) => (
        <select id={id} value={value ?? ''} disabled={locked} onChange={(e) => onChange(e.target.value ? Number(e.target.value) : null)}>
          <option value="">{allowAll ? 'همهٔ شرکت‌ها' : '— انتخاب کنید —'}</option>
          {items.map((c) => <option key={c.id} value={c.id}>{c.title}</option>)}
        </select>
      )}
    </Field>
  );
}

export function useReasons(type: ReasonType): Reason[] {
  const api = useApi();
  const [list, setList] = useState<Reason[]>([]);
  useEffect(() => { api.basicInfo.reasons(type).then(setList).catch(() => setList([])); }, [api, type]);
  return list;
}

export function saveDownload(file: DownloadedFile) {
  if (typeof URL.createObjectURL !== 'function') return;
  const url = URL.createObjectURL(file.content);
  const a = document.createElement('a');
  a.href = url;
  a.download = file.fileName;
  a.click();
  setTimeout(() => URL.revokeObjectURL(url), 1000);
}

/**
 * فرم + خطا + وضعیت ارسال برای هر Command.
 * اگر errors داده شود و خطایی داشته باشد، Command اجرا نمی‌شود. خطای فیلدها پس از اولین تلاش ارسال
 * نمایش داده می‌شوند (نه هنگام تایپ اول) و با اصلاح هر فیلد همان لحظه برداشته می‌شوند.
 */
export function useSubmit() {
  const [error, setError] = useState<string | null>(null);
  const [message, setMessage] = useState<string | null>(null);
  const [busy, setBusy] = useState(false);
  const [attempted, setAttempted] = useState(false);
  const submit = async (fn: () => Promise<unknown>, success?: string, errors?: FieldErrors) => {
    setAttempted(true);
    if (errors && errorMessages(errors).length) { setError(null); setMessage(null); return false; }
    setBusy(true); setError(null); setMessage(null);
    try { await fn(); if (success) setMessage(success); setAttempted(false); return true; }
    catch (e) { setError((e as Error).message); return false; }
    finally { setBusy(false); }
  };
  /** خطای یک فیلد، فقط پس از تلاش ارسال. */
  const fieldError = (msg: string | null | undefined) => (attempted && msg ? msg : null);
  /** متن هشدار فرم: خطای سرور، یا خلاصهٔ خطاهای فیلدها پس از تلاش ارسال. */
  const alertText = (errors?: FieldErrors) => error ?? (attempted && errors && errorMessages(errors).length ? errorMessages(errors).join(' ') : null);
  return { error, message, busy, submit, setError, setMessage, fieldError, alertText };
}

/** صفحه‌بندی ساده: فقط وقتی بیش از یک صفحه هست نمایش داده می‌شود. */
export function Pager({ page, pageSize, total, onChange }: { page: number; pageSize: number; total: number; onChange: (p: number) => void }) {
  const pages = Math.max(1, Math.ceil(total / Math.max(1, pageSize)));
  if (pages <= 1) return null;
  return (
    <nav className="pager" aria-label="صفحه‌بندی">
      <button type="button" className="btn small ghost" disabled={page <= 1} onClick={() => onChange(page - 1)}>صفحهٔ قبل</button>
      <span>صفحهٔ {page.toLocaleString('fa-IR')} از {pages.toLocaleString('fa-IR')}</span>
      <button type="button" className="btn small ghost" disabled={page >= pages} onClick={() => onChange(page + 1)}>صفحهٔ بعد</button>
    </nav>
  );
}
