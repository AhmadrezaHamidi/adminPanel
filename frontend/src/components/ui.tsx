import { useEffect, useId, useRef, useState, type ReactNode } from 'react';
import { useApi } from '../api/ApiContext';
import type { CompanyStatus, DownloadedFile, LoanStatus, LookupItem, PersonnelStatus, Reason, ReasonType } from '../api/types';
import { useAuth } from '../auth/AuthContext';
import type { Resource } from '../auth/permissions';
import { fmt, isoToJalali, jalaliToIso, parseAmount, tomanWords, toman } from '../lib/format';
import { IconClose, IconInbox } from './icons';

/** فقط اگر کاربر مجوز دارد نمایش بده (دکمه‌ها برای «فقط مشاهده» مخفی‌اند، نه غیرفعال). */
export function Can({ perm, resource, children }: { perm: string; resource?: Resource; children: ReactNode }) {
  const { can } = useAuth();
  return can(perm, resource) ? <>{children}</> : null;
}

/** فیلد فرم؛ `required` فقط نشانگر بصری (ستاره با CSS) است و در نام برچسب نمی‌آید، `error` زیر ورودی با نقش alert. */
export function Field({ label, children, hint, required, error }: { label: string; children: (id: string) => ReactNode; hint?: ReactNode; required?: boolean; error?: ReactNode }) {
  const id = useId();
  return (
    <div className={error ? 'field has-error' : 'field'}>
      <label htmlFor={id} className={required ? 'required' : undefined}>{label}</label>
      {children(id)}
      {hint && <div className="hint">{hint}</div>}
      {error && <div className="field-error" role="alert">{error}</div>}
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

/**
 * ردیف‌های وضعیت جدول داخل `<tbody>`: اسکلت هنگام بارگذاری و حالت خالی با آیکون و راهنما.
 * متن خالی همان متن قبلی جدول است تا صفحه‌خوان و تست‌ها همان را ببینند.
 */
export function TableState({ cols, loading, empty, text, hint, rows = 4 }: { cols: number; loading?: boolean; empty?: boolean; text: string; hint?: ReactNode; rows?: number }) {
  if (loading) {
    return (
      <>
        {Array.from({ length: rows }, (_, i) => (
          <tr key={i} aria-hidden="true" className="skeleton-row">
            <td colSpan={cols}><span className={`skeleton line ${i % 2 ? 'w80' : ''}`} /></td>
          </tr>
        ))}
        <tr className="sr-only-row"><td colSpan={cols} role="status"><span className="sr-only">در حال بارگذاری…</span></td></tr>
      </>
    );
  }
  if (!empty) return null;
  return (
    <tr className="empty-row">
      <td colSpan={cols}>
        <div className="empty">
          <IconInbox size={28} />
          <strong>{text}</strong>
          {hint && <span className="muted">{hint}</span>}
        </div>
      </td>
    </tr>
  );
}

/** اندازهٔ صفحهٔ فهرست‌ها در UI (سرور ۱ تا ۱۰۰ می‌پذیرد). */
export const PAGE_SIZE = 25;

/** کنترل صفحه‌بندی زیر جدول: «نمایش ۱–۲۵ از ۱۴۰» + قبلی/بعدی؛ وقتی فقط یک صفحه است فقط شمارش را نشان می‌دهد. */
export function Pager({ page, pageSize, totalCount, onPage, label = 'صفحه‌بندی' }: { page: number; pageSize: number; totalCount: number; onPage: (p: number) => void; label?: string }) {
  if (!totalCount) return null;
  const pages = Math.max(1, Math.ceil(totalCount / pageSize));
  const from = (page - 1) * pageSize + 1;
  const to = Math.min(page * pageSize, totalCount);
  return (
    <nav className="pager" aria-label={label}>
      <span className="muted small" aria-live="polite">نمایش {faDigits(from)}–{faDigits(to)} از {faDigits(totalCount)}</span>
      {pages > 1 && (
        <span className="pager-buttons">
          <button type="button" className="btn small ghost" disabled={page <= 1} onClick={() => onPage(page - 1)}>صفحهٔ قبل</button>
          <span className="small" aria-current="page">صفحهٔ {faDigits(page)} از {faDigits(pages)}</span>
          <button type="button" className="btn small ghost" disabled={page >= pages} onClick={() => onPage(page + 1)}>صفحهٔ بعد</button>
        </span>
      )}
    </nav>
  );
}

/** دکمهٔ ارسال فرم: وقتی busy است چرخندهٔ کوچک نشان می‌دهد و `aria-busy` می‌گیرد (متن دکمه عوض نمی‌شود). */
export function SubmitButton({ busy, children, className = 'btn', type = 'submit', disabled, onClick }: { busy: boolean; children: ReactNode; className?: string; type?: 'submit' | 'button'; disabled?: boolean; onClick?: () => void }) {
  return (
    <button type={type} className={className} disabled={busy || disabled} aria-busy={busy || undefined} onClick={onClick}>
      {busy && <span className="spinner" aria-hidden="true" />}
      {children}
    </button>
  );
}

export const Money =({ value }: { value: number | null | undefined }) =>
  value == null ? <span>—</span> : <span title={tomanWords(value)}>{fmt(value)} ریال <small className="muted">({fmt(toman(value))} تومان)</small></span>;

/** مبلغ با جداکنندهٔ سه‌رقمی و نمایش زندهٔ «به حروف» (معیار: هرجا عدد ثبت می‌شود). */
export function MoneyInput({ id, value, onChange, disabled, label }: { id?: string; value: number | null; onChange: (v: number | null) => void; disabled?: boolean; label?: string }) {
  const [text, setText] = useState(value == null ? '' : value.toLocaleString('en-US'));
  useEffect(() => { setText((t) => (parseAmount(t) === value ? t : value == null ? '' : value.toLocaleString('en-US'))); }, [value]);
  return (
    <>
      <input id={id} aria-label={label} inputMode="numeric" dir="ltr" value={text} disabled={disabled}
        onChange={(e) => { setText(e.target.value); onChange(parseAmount(e.target.value)); }} />
      {value ? <div className="hint words">{tomanWords(value)}</div> : null}
    </>
  );
}

/** تاریخ شمسی «۱۴۰۵/۰۷/۲۰» ← ISO */
export function DateInput({ id, value, onChange, label }: { id?: string; value: string; onChange: (iso: string) => void; label?: string }) {
  const [text, setText] = useState(value ? isoToJalali(value) : '');
  // فقط وقتی مقدار از بیرون عوض شد متن را بازنویسی کن، نه وسط تایپ کاربر
  useEffect(() => { setText((t) => ((jalaliToIso(t) ?? '') === value ? t : value ? isoToJalali(value) : '')); }, [value]);
  return (
    <input id={id} aria-label={label} placeholder="۱۴۰۵/۰۷/۲۰" dir="ltr" value={text}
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

/** فرم + خطا + وضعیت ارسال برای هر Command. */
export function useSubmit() {
  const [error, setError] = useState<string | null>(null);
  const [message, setMessage] = useState<string | null>(null);
  const [busy, setBusy] = useState(false);
  const submit = async (fn: () => Promise<unknown>, success?: string) => {
    setBusy(true); setError(null); setMessage(null);
    try { await fn(); if (success) setMessage(success); return true; }
    catch (e) { setError((e as Error).message); return false; }
    finally { setBusy(false); }
  };
  return { error, message, busy, submit, setError, setMessage };
}
