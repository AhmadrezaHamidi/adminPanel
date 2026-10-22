import { useState } from 'react';
import { useApi } from '../api/ApiContext';
import { Decision, LoanStatus, ReasonType, type LoanRequestListItem, type PostStage } from '../api/types';
import { useAuth } from '../auth/AuthContext';
import { DecisionModal } from '../components/DecisionModal';
import { Alert, CompanyPicker, LoanChip, Modal, Money, Field, useReasons, useSubmit } from '../components/ui';
import { faDigits, isoDateTimeToJalali } from '../lib/format';
import { useLoad } from '../lib/useLoad';

const STAGES: [PostStage, string][] = [[1, 'تشکیل پرونده در شعبه'], [2, 'دریافت تسهیلات از امید بانک'], [3, 'دریافت تسهیلات در شعبه'], [4, 'عدم اعطای تسهیلات غیرحضوری']];

/** تب «تأیید مدیر شرکت» — فقط تأییدشده‌های اینجا به «تأیید اعتبارات» می‌روند. */
export function ManagerApprovalPage() {
  const api = useApi();
  const [companyId, setCompanyId] = useState<number | null>(null);
  return (
    <section className="card">
      <h2>درخواست‌های در انتظار تأیید مدیر شرکت</h2>
      <p className="muted">فقط درخواست‌هایی که اینجا تأیید شوند، برای بررسی به مرحلهٔ «تأیید اعتبارات» می‌روند.</p>
      <CompanyPicker value={companyId} onChange={setCompanyId} />
      {companyId ? (
        <Queue key={companyId} pending={LoanStatus.PendingManager} approveKey="facility.manager-approval.approve" rejectKey="facility.manager-approval.reject"
          load={() => api.approvals.managerQueue({ companyId })} decide={(input) => api.approvals.managerDecide(input)} />
      ) : <p className="muted">ابتدا یک شرکت انتخاب کنید.</p>}
    </section>
  );
}

/** تب «تأیید اعتبارات» — US-B7، B8؛ فیلتر شرکت، گروهی با «انتخاب همه». */
export function CreditApprovalPage() {
  const api = useApi();
  const [companyId, setCompanyId] = useState<number | null>(null);
  return (
    <section className="card">
      <h2>درخواست‌های ثبت‌شده</h2>
      <CompanyPicker value={companyId} onChange={setCompanyId} allowAll />
      <Queue key={companyId ?? 0} pending={LoanStatus.PendingCredit} approveKey="facility.credit-approval.approve" rejectKey="facility.credit-approval.reject" withAttachment withStage
        load={() => api.approvals.creditQueue({ companyId: companyId ?? undefined })} decide={(input) => api.approvals.creditDecide(input)} />
    </section>
  );
}

/** تب «تأیید شعبهٔ دیجیتال» — Q9، Q14؛ فقط وقتی در اطلاعات پایه روشن باشد درخواستی به این مرحله می‌رسد. */
export function DigitalApprovalPage() {
  const api = useApi();
  const [companyId, setCompanyId] = useState<number | null>(null);
  return (
    <section className="card">
      <h2>درخواست‌های در انتظار تأیید شعبهٔ دیجیتال</h2>
      <p className="muted">اگر مرحلهٔ «تأیید شعبهٔ دیجیتال» در اطلاعات پایه فعال باشد، درخواست‌های تأییدشده در «تأیید اعتبارات» برای تصمیم نهایی به اینجا می‌آیند.</p>
      <CompanyPicker value={companyId} onChange={setCompanyId} allowAll />
      <Queue key={companyId ?? 0} pending={LoanStatus.PendingDigital} approveKey="facility.digital-approval.decide" rejectKey="facility.digital-approval.decide" withAttachment
        load={() => api.approvals.digitalQueue({ companyId: companyId ?? undefined })} decide={(input) => api.approvals.digitalDecide(input)} />
    </section>
  );
}

function Queue({ pending, load, decide, approveKey, rejectKey, withAttachment, withStage }: {
  pending: LoanStatus;
  load: () => Promise<{ items: LoanRequestListItem[] }>;
  decide: (input: { requestIds: number[]; decision: Decision; reasonId?: number | null; description?: string | null; attachment?: File | null }) => Promise<{ processed: number; skipped: { requestId: number; reason: string }[] }>;
  approveKey: string; rejectKey: string; withAttachment?: boolean; withStage?: boolean;
}) {
  const { can } = useAuth();
  const { data, error, reload } = useLoad(load, []);
  const [selected, setSelected] = useState<number[]>([]);
  const [decision, setDecision] = useState<{ decision: Decision; ids: number[] } | null>(null);
  const [result, setResult] = useState<string | null>(null);
  const items = data?.items ?? [];
  // صف اعتبارات «در انتظار دیجیتال» را هم نشان می‌دهد؛ فقط وضعیت انتظارِ همین مرحله قابل تصمیم است.
  const actionable = (r: LoanRequestListItem) => r.status === pending;
  const res = (r: LoanRequestListItem) => ({ companyId: r.companyId, branchCode: r.branchCode });
  const canApprove = (r: LoanRequestListItem) => can(approveKey, res(r));
  const canReject = (r: LoanRequestListItem) => can(rejectKey, res(r));
  const decidable = items.filter((r) => actionable(r) && (canApprove(r) || canReject(r)));
  const anyApprove = can(approveKey);
  const anyReject = can(rejectKey);
  const toggle = (id: number) => setSelected(selected.includes(id) ? selected.filter((x) => x !== id) : [...selected, id]);

  return (
    <>
      {decidable.length > 0 && (
        <div className="toolbar">
          <label><input type="checkbox" aria-label="انتخاب همه" checked={selected.length === decidable.length} onChange={(e) => setSelected(e.target.checked ? decidable.map((r) => r.id) : [])} /> انتخاب همه</label>
          {anyApprove && <button type="button" className="btn small" disabled={!selected.length} onClick={() => setDecision({ decision: Decision.Approve, ids: selected })}>تأیید گروهی</button>}
          {anyReject && <button type="button" className="btn small danger" disabled={!selected.length} onClick={() => setDecision({ decision: Decision.Reject, ids: selected })}>رد گروهی</button>}
        </div>
      )}
      <Alert>{error}</Alert>
      <Alert kind="success">{result}</Alert>
      <div className="table-wrap">
        <table aria-label="صف تأیید">
          <thead><tr><th></th><th>شرکت</th><th>پرسنل</th><th>طرح</th><th>مبلغ</th><th>تاریخ ثبت</th><th>تاریخ تأیید/رد</th><th>توضیحات</th><th>وضعیت</th>{withStage && <th>مرحله پس از تأیید</th>}<th>عملیات</th></tr></thead>
          <tbody>
            {items.map((r) => (
              <tr key={r.id}>
                <td>{decidable.includes(r) && <input type="checkbox" aria-label={`انتخاب ${r.personnelName}`} checked={selected.includes(r.id)} onChange={() => toggle(r.id)} />}</td>
                <td>{r.companyName}</td><td>{r.personnelName}</td><td>{r.planTitle}</td><td><Money value={r.amount} /></td>
                <td>{isoDateTimeToJalali(r.createdAt)}</td><td>{r.decidedAt ? isoDateTimeToJalali(r.decidedAt) : '—'}</td><td className="small">{r.description ?? '—'}</td>
                <td><LoanChip status={r.status} /></td>
                {withStage && <td>{r.status === LoanStatus.Approved && <StageCell request={r} onChanged={reload} />}</td>}
                <td className="actions">
                  {actionable(r) && canApprove(r) && <button type="button" className="btn small" onClick={() => setDecision({ decision: Decision.Approve, ids: [r.id] })}>تأیید {r.personnelName}</button>}
                  {actionable(r) && canReject(r) && <button type="button" className="btn small danger" onClick={() => setDecision({ decision: Decision.Reject, ids: [r.id] })}>رد {r.personnelName}</button>}
                </td>
              </tr>
            ))}
            {!items.length && <tr><td colSpan={11} className="muted">درخواستی وجود ندارد.</td></tr>}
          </tbody>
        </table>
      </div>
      {decision && (
        <DecisionModal decision={decision.decision} count={decision.ids.length} withAttachment={withAttachment} onCancel={() => setDecision(null)}
          onConfirm={async ({ reasonId, description, attachment }) => {
            const r = await decide({ requestIds: decision.ids, decision: decision.decision, reasonId, description, attachment });
            setResult(`${faDigits(r.processed)} درخواست ثبت شد.${r.skipped.length ? ` ${faDigits(r.skipped.length)} مورد رد شد: ${r.skipped.map((x) => x.reason).join('، ')}` : ''}`);
            setDecision(null); setSelected([]); await reload();
          }} />
      )}
    </>
  );
}

function StageCell({ request, onChanged }: { request: LoanRequestListItem; onChanged: () => Promise<void> }) {
  const api = useApi();
  const { can } = useAuth();
  const reasons = useReasons(ReasonType.RemoteGrantDenied);
  const [asking, setAsking] = useState(false);
  const [reasonId, setReasonId] = useState<number | null>(null);
  const s = useSubmit();
  const current = STAGES.find(([v]) => v === request.postStage)?.[1] ?? '—';
  if (!can('facility.credit-approval.stage', { companyId: request.companyId, branchCode: request.branchCode })) return <span>{current}</span>;
  const set = (stage: PostStage, reason?: number | null) => s.submit(async () => { await api.approvals.setPostStage(request.id, stage, reason ?? null); await onChanged(); });
  return (
    <>
      <select aria-label={`مرحله پس از تأیید ${request.personnelName}`} value={request.postStage ?? ''}
        onChange={(e) => { const v = Number(e.target.value) as PostStage; if (v === 4) setAsking(true); else if (v) void set(v); }}>
        <option value="">— انتخاب کنید —</option>{STAGES.map(([v, t]) => <option key={v} value={v}>{t}</option>)}
      </select>
      <Alert>{s.error}</Alert>
      {asking && (
        <Modal title="علت عدم اعطای تسهیلات غیرحضوری" onClose={() => setAsking(false)}>
          <Field label="علت">{(id) => <select id={id} value={reasonId ?? ''} onChange={(e) => setReasonId(Number(e.target.value) || null)}><option value="">— انتخاب کنید —</option>{reasons.map((r) => <option key={r.id} value={r.id}>{r.title}</option>)}</select>}</Field>
          <button type="button" className="btn" onClick={async () => { if (await set(4, reasonId)) setAsking(false); }}>ثبت مرحله</button>
          <Alert>{s.error}</Alert>
        </Modal>
      )}
    </>
  );
}
