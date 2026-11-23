import { useState } from 'react';
import { useApi } from '../api/ApiContext';
import { Decision, LoanStatus, ReasonType, type LoanRequestListItem, type PostStage } from '../api/types';
import { useAuth } from '../auth/AuthContext';
import { DecisionModal } from '../components/DecisionModal';
import { Alert, CompanyPicker, EmptyState, LoanChip, Modal, Money, Field, TableStatus, useReasons, useSubmit } from '../components/ui';
import { faDigits, isoDateTimeToJalali } from '../lib/format';
import { required } from '../lib/validate';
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
        <Queue key={companyId} approveKey="facility.manager-approval.approve" rejectKey="facility.manager-approval.reject" pending={LoanStatus.PendingManager}
          load={() => api.approvals.managerQueue({ companyId })} decide={(input) => api.approvals.managerDecide(input)} />
      ) : <EmptyState title="ابتدا یک شرکت انتخاب کنید.">صف تأیید پس از انتخاب شرکت نمایش داده می‌شود.</EmptyState>}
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
      <Queue key={companyId ?? 0} approveKey="facility.credit-approval.approve" rejectKey="facility.credit-approval.reject" withAttachment withStage
        pending={LoanStatus.PendingCredit}
        load={() => api.approvals.creditQueue({ companyId: companyId ?? undefined })} decide={(input) => api.approvals.creditDecide(input)} />
      <DigitalQueue companyId={companyId} />
    </section>
  );
}

/** Q14/Q9: صف «تأیید شعبهٔ دیجیتال» — فقط برای کسی که تصمیم این مرحله را دارد (ادمین و شعبهٔ دیجیتال). */
function DigitalQueue({ companyId }: { companyId: number | null }) {
  const api = useApi();
  const { can } = useAuth();
  if (!can('facility.digital-approval.decide')) return null;
  return (
    <div className="subcard" aria-label="صف تأیید شعبهٔ دیجیتال">
      <h3>در انتظار تأیید شعبهٔ دیجیتال</h3>
      <p className="muted">فقط وقتی این مرحله در اطلاعات پایه فعال باشد، درخواست‌های تأییدشده در اعتبارات اینجا می‌آیند.</p>
      <Queue key={`d${companyId ?? 0}`} label="صف تأیید شعبهٔ دیجیتال" approveKey="facility.digital-approval.decide" rejectKey="facility.digital-approval.decide" withAttachment
        pending={LoanStatus.PendingDigital}
        load={() => api.approvals.digitalQueue({ companyId: companyId ?? undefined })} decide={(input) => api.approvals.digitalDecide(input)} />
    </div>
  );
}

function Queue({ load, decide, approveKey, rejectKey, withAttachment, withStage, pending, label = 'صف تأیید' }: {
  load: () => Promise<{ items: LoanRequestListItem[] }>;
  decide: (input: { requestIds: number[]; decision: Decision; reasonId?: number | null; description?: string | null; attachment?: File | null }) => Promise<{ processed: number; skipped: { requestId: number; reason: string }[] }>;
  approveKey: string; rejectKey: string; withAttachment?: boolean; withStage?: boolean;
  /** وضعیتی که در این صف قابل تصمیم است */
  pending: LoanStatus; label?: string;
}) {
  const { can, isSystemAdmin } = useAuth();
  const { data, error, loading, reload } = useLoad(load, []);
  const [selected, setSelected] = useState<number[]>([]);
  const [decision, setDecision] = useState<{ decision: Decision; ids: number[] } | null>(null);
  const [result, setResult] = useState<string | null>(null);
  const items = data?.items ?? [];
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
        <table aria-label={label}>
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
            <TableStatus loading={loading && !data} empty={!error && !items.length} colSpan={11} title="درخواستی وجود ندارد.">درخواست‌های در انتظار تصمیم شما اینجا نمایش داده می‌شوند.</TableStatus>
          </tbody>
        </table>
      </div>
      {decision && (
        <DecisionModal decision={decision.decision} count={decision.ids.length} withAttachment={withAttachment} required={isSystemAdmin && !!withAttachment} optionalReject={pending === LoanStatus.PendingManager} onCancel={() => setDecision(null)}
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
  const set = (stage: PostStage, reason?: number | null) => s.submit(async () => { await api.approvals.setPostStage(request.id, stage, reason ?? null); await onChanged(); },
    undefined, stage === 4 ? { reason: required(reason, 'انتخاب علت عدم اعطای تسهیلات غیرحضوری الزامی است.') } : undefined);
  const errors = { reason: required(reasonId, 'انتخاب علت عدم اعطای تسهیلات غیرحضوری الزامی است.') };
  return (
    <>
      <select aria-label={`مرحله پس از تأیید ${request.personnelName}`} value={request.postStage ?? ''}
        onChange={(e) => { const v = Number(e.target.value) as PostStage; if (v === 4) setAsking(true); else if (v) void set(v); }}>
        <option value="">— انتخاب کنید —</option>{STAGES.map(([v, t]) => <option key={v} value={v}>{t}</option>)}
      </select>
      {!asking && <Alert>{s.error}</Alert>}
      {asking && (
        <Modal title="علت عدم اعطای تسهیلات غیرحضوری" onClose={() => setAsking(false)}>
          <Field label="علت" required error={s.fieldError(errors.reason)}>{(id, a11y) => <select id={id} {...a11y} value={reasonId ?? ''} onChange={(e) => setReasonId(Number(e.target.value) || null)}><option value="">— انتخاب کنید —</option>{reasons.map((r) => <option key={r.id} value={r.id}>{r.title}</option>)}</select>}</Field>
          <Alert>{s.alertText(errors)}</Alert>
          <button type="button" className="btn" disabled={s.busy} onClick={async () => { if (await set(4, reasonId)) setAsking(false); }}>ثبت مرحله</button>
        </Modal>
      )}
    </>
  );
}
