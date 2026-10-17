import { useEffect, useMemo, useState } from 'react';
import { useApi } from '../api/ApiContext';
import { Eligibility, ReasonType, type AllocationMode, type CompanyCredit, type LoanPreview, type LoanRequestListItem, type PersonnelListItem } from '../api/types';
import { useAuth } from '../auth/AuthContext';
import { Alert, CompanyPicker, DateInput, Field, LoanChip, Modal, Money, MoneyInput, SubmitButton, TableState, useReasons, useSubmit } from '../components/ui';
import { faDigits, isoDateTimeToJalali } from '../lib/format';
import { useLoad } from '../lib/useLoad';

/** تب «تخصیص وام» — US-E4، E5، D2..D6. */
export function LoansPage() {
  const [companyId, setCompanyId] = useState<number | null>(null);
  return (
    <>
      <section className="card">
        <h2>تخصیص وام</h2>
        <CompanyPicker value={companyId} onChange={setCompanyId} />
        {!companyId && <p className="muted">ابتدا یک شرکت انتخاب کنید.</p>}
      </section>
      {companyId && <CompanyLoans key={companyId} companyId={companyId} />}
    </>
  );
}

const BANNER_KIND: Record<number, 'success' | 'warning' | 'error'> = { [Eligibility.Allowed]: 'success', [Eligibility.NotTransferDay]: 'warning', [Eligibility.IntroductionNotYetAllowed]: 'error', [Eligibility.ContractInactive]: 'error' };

function CompanyLoans({ companyId }: { companyId: number }) {
  const api = useApi();
  const { can } = useAuth();
  const res = { companyId };
  const credit = useLoad(() => (can('facility.loans.credit.view') ? api.loans.credit(companyId) : Promise.resolve(null)), [companyId]);
  const requests = useLoad(() => api.loans.search({ companyId }), [companyId]);
  const reloadAll = async () => { await Promise.all([credit.reload(), requests.reload()]); };
  return (
    <>
      {credit.data && <CreditSummary credit={credit.data} />}
      <Alert>{credit.error}</Alert>
      {credit.data && can('facility.loans.create', res) && <RequestForm companyId={companyId} credit={credit.data} onCreated={reloadAll} />}
      <RequestList items={requests.data?.items ?? []} error={requests.error} loading={!requests.data && !requests.error} onChanged={reloadAll} />
    </>
  );
}

function CreditSummary({ credit }: { credit: CompanyCredit }) {
  return (
    <section className="card">
      <Alert kind={BANNER_KIND[credit.banner.status]}>{credit.banner.message}</Alert>
      <div className="kpis">
        <div className="kpi"><div className="muted">مانده اعتبار ماه</div><Money value={credit.monthRemainingCredit} /></div>
        <div className="kpi"><div className="muted">مجموع میانگین مبنای محاسبهٔ اعتبار</div><Money value={credit.totalAverageBase} /></div>
        <div className="kpi"><div className="muted">میانگین ماه جاری</div><Money value={credit.currentMonthAverage} /></div>
      </div>
      <div className="table-wrap">
        <table aria-label="اعتبار طرح‌ها">
          <thead><tr><th>نوع تسهیلات</th><th>نرخ</th><th>مدت</th><th>سهم از میانگین</th><th>درصد قابل‌استفاده</th><th>اعتبار ایجادشده (تجمعی)</th><th>تخصیص‌یافته</th><th>مانده اعتبار ماه</th></tr></thead>
          <tbody>
            {credit.plans.map((p) => (
              <tr key={p.planId}>
                <td>{p.contractType}</td><td>{faDigits(p.rate)}٪</td><td>{faDigits(p.termMonths)} ماه</td><td><Money value={p.shareOfAverage} /></td>
                <td>{faDigits(p.usablePercent)}٪</td><td><Money value={p.createdCredit} /></td><td><Money value={p.allocated} /></td><td><Money value={p.remainingThisMonth} /></td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>
    </section>
  );
}

function RequestForm({ companyId, credit, onCreated }: { companyId: number; credit: CompanyCredit; onCreated: () => Promise<void> }) {
  const api = useApi();
  const staff = useLoad(() => api.personnel.search({ companyId, onlyAvailableForLoan: true }), [companyId, credit]);
  const [planId, setPlanId] = useState<number | null>(credit.plans[0]?.planId ?? null);
  const [baseDate, setBaseDate] = useState(credit.baseDate);
  const [mode, setMode] = useState<AllocationMode>(1);
  const [amount, setAmount] = useState<number | null>(null);
  const [picked, setPicked] = useState<Record<number, { amount: number | null; order: number }>>({});
  const [hint, setHint] = useState<LoanPreview | null>(null);
  const s = useSubmit();
  const blocked = credit.banner.status !== Eligibility.Allowed;

  const items = useMemo(
    () => Object.entries(picked).map(([id, v]) => ({ personnelId: Number(id), amount: mode === 2 ? v.amount : null, paymentOrder: v.order })),
    [picked, mode],
  );

  useEffect(() => {
    if (!planId) return;
    let alive = true;
    api.loans.preview(companyId, { planId, baseDate, mode, amount, items }).then((p) => alive && setHint(p)).catch(() => alive && setHint(null));
    return () => { alive = false; };
  }, [api, companyId, planId, baseDate, mode, amount, items]);

  const toggle = (p: PersonnelListItem) => {
    const next = { ...picked };
    if (next[p.id]) delete next[p.id];
    else next[p.id] = { amount: null, order: p.priority };
    setPicked(next);
  };

  return (
    <section className="card" aria-label="ثبت درخواست تخصیص وام">
      <h2>ثبت درخواست تخصیص وام به پرسنل</h2>
      <p className="muted">ابتدا طرح را انتخاب کنید، سپس پرسنل و مبلغ وام. فقط طرح‌های مندرج در تفاهم‌نامهٔ این شرکت قابل انتخاب است.</p>
      <div className="grid3">
        <Field label="طرح" required>
          {(id) => <select id={id} value={planId ?? ''} onChange={(e) => setPlanId(e.target.value ? Number(e.target.value) : null)}>
            <option value="">— انتخاب طرح —</option>{credit.plans.map((p) => <option key={p.planId} value={p.planId}>{p.title}</option>)}
          </select>}
        </Field>
        <Field label="تاریخ مبنای محاسبهٔ اعتبار (شمسی)">{(id) => <DateInput id={id} value={baseDate} onChange={setBaseDate} />}</Field>
        <fieldset className="field">
          <legend>نوع تخصیص</legend>
          <label><input type="radio" name="mode" checked={mode === 1} onChange={() => setMode(1)} /> مبلغ یکسان برای همه</label>
          <label><input type="radio" name="mode" checked={mode === 2} onChange={() => setMode(2)} /> مبلغ متفاوت برای هرکس</label>
        </fieldset>
      </div>
      {mode === 1 && <Field label="مبلغ وام برای هر نفر (ریال)">{(id) => <MoneyInput id={id} value={amount} onChange={setAmount} />}</Field>}

      <h3>انتخاب پرسنل <span className="muted">({faDigits(items.length)} نفر انتخاب‌شده)</span></h3>
      <div className="table-wrap">
        <table aria-label="انتخاب پرسنل برای وام">
          <thead><tr><th>انتخاب</th><th>اولویت پرسنل</th><th>نام</th><th>کد پرسنلی</th><th>ترتیب پرداخت</th>{mode === 2 && <th>مبلغ</th>}</tr></thead>
          <tbody>
            {staff.data?.items.map((p) => (
              <tr key={p.id}>
                <td><input type="checkbox" aria-label={`انتخاب ${p.fullName}`} checked={!!picked[p.id]} onChange={() => toggle(p)} /></td>
                <td>{faDigits(p.priority)}</td><td>{p.fullName}</td><td>{p.personnelCode}</td>
                <td>{picked[p.id] && <input aria-label={`ترتیب پرداخت ${p.fullName}`} type="number" min={1} max={9999} value={picked[p.id].order}
                  onChange={(e) => setPicked({ ...picked, [p.id]: { ...picked[p.id], order: Number(e.target.value) } })} />}</td>
                {mode === 2 && <td>{picked[p.id] && <MoneyInput label={`مبلغ ${p.fullName}`} value={picked[p.id].amount} onChange={(v) => setPicked({ ...picked, [p.id]: { ...picked[p.id], amount: v } })} />}</td>}
              </tr>
            ))}
            <TableState cols={mode === 2 ? 6 : 5} loading={!staff.data && !staff.error} empty={!!staff.data && !staff.data.items.length} text="پرسنل تأییدشدهٔ بدون درخواست باز وجود ندارد." />
          </tbody>
        </table>
      </div>

      <div className="suggestion" data-testid="loan-hints" aria-live="polite">
        {hint?.messages.map((m, i) => <div key={i} className={`hint-l${m.level}`}>{m.text}</div>)}
      </div>
      <Alert>{s.error}</Alert>
      <Alert kind="success">{s.message}</Alert>
      <SubmitButton busy={s.busy} type="button" disabled={blocked || !hint?.isAllowed}
        onClick={() => void s.submit(async () => {
          await api.loans.create(companyId, { planId: planId!, baseDate, mode, amount, items });
          setPicked({}); setAmount(null); await onCreated();
        }, 'درخواست ثبت شد و به صف «تأیید مدیر شرکت» رفت.')}>
        ثبت درخواست برای پرسنل انتخاب‌شده
      </SubmitButton>
    </section>
  );
}

function RequestList({ items, error, loading, onChanged }: { items: LoanRequestListItem[]; error: string | null; loading: boolean; onChanged: () => Promise<void> }) {
  const api = useApi();
  const { can } = useAuth();
  const [cancelling, setCancelling] = useState<LoanRequestListItem | null>(null);
  const s = useSubmit();
  return (
    <section className="card">
      <h2>درخواست‌های وام این شرکت</h2>
      <Alert>{error ?? s.error}</Alert>
      <div className="table-wrap">
        <table aria-label="درخواست‌های وام">
          <thead><tr><th>پرسنل</th><th>طرح</th><th>مبلغ</th><th>تاریخ ثبت</th><th>تاریخ تأیید/رد</th><th>وضعیت</th><th>عملیات</th></tr></thead>
          <tbody>
            {items.map((r) => (
              <tr key={r.id}>
                <td>{r.personnelName}</td><td>{r.planTitle}</td><td><Money value={r.amount} /></td><td>{isoDateTimeToJalali(r.createdAt)}</td>
                <td>{r.decidedAt ? isoDateTimeToJalali(r.decidedAt) : '—'}</td><td><LoanChip status={r.status} />{r.description && <div className="hint">{r.description}</div>}</td>
                <td className="actions">
                  {r.status === 1 && can('facility.loans.members.edit', { companyId: r.companyId, branchCode: r.branchCode }) && (
                    <button type="button" className="btn small ghost" onClick={() => void s.submit(async () => { await api.loans.removeMember(r.batchId, r.id); await onChanged(); })}>حذف {r.personnelName} از درخواست</button>
                  )}
                  {r.canCancel && <button type="button" className="btn small danger" onClick={() => setCancelling(r)}>لغو درخواست {r.personnelName}</button>}
                </td>
              </tr>
            ))}
            <TableState cols={7} loading={loading} empty={!items.length} text="درخواستی ثبت نشده است." hint="درخواست‌های وام این شرکت اینجا نمایش داده می‌شود." />
          </tbody>
        </table>
      </div>
      {cancelling && <CancelLoan request={cancelling} onClose={() => setCancelling(null)} onDone={async () => { setCancelling(null); await onChanged(); }} />}
    </section>
  );
}

function CancelLoan({ request, onClose, onDone }: { request: LoanRequestListItem; onClose: () => void; onDone: () => Promise<void> }) {
  const api = useApi();
  const reasons = useReasons(ReasonType.LoanCancel);
  const [reasonId, setReasonId] = useState<number | null>(null);
  const [description, setDescription] = useState('');
  const s = useSubmit();
  return (
    <Modal title={`لغو درخواست ${request.personnelName}`} onClose={onClose}>
      <Field label="دلیل لغو" required>{(id) => <select id={id} value={reasonId ?? ''} onChange={(e) => setReasonId(e.target.value ? Number(e.target.value) : null)}><option value="">— انتخاب کنید —</option>{reasons.map((r) => <option key={r.id} value={r.id}>{r.title}</option>)}</select>}</Field>
      <Field label="توضیحات">{(id) => <textarea id={id} value={description} onChange={(e) => setDescription(e.target.value)} />}</Field>
      <Alert>{s.error}</Alert>
      <div className="form-actions">
        <SubmitButton busy={s.busy} type="button" className="btn danger" onClick={() => void s.submit(async () => { await api.loans.cancel(request.id, reasonId ?? 0, description); await onDone(); })}>ثبت لغو</SubmitButton>
        <button type="button" className="btn ghost" onClick={onClose}>انصراف</button>
      </div>
    </Modal>
  );
}
