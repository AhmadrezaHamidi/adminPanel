import { useState } from 'react';
import { useApi } from '../api/ApiContext';
import { Decision, PersonnelStatus, ReasonType, type PersonnelInput, type PersonnelListItem, type PersonnelImportResult } from '../api/types';
import { useAuth } from '../auth/AuthContext';
import { DecisionModal } from '../components/DecisionModal';
import { Alert, CompanyPicker, DateInput, EmptyState, Field, Modal, Pager, PersonnelChip, TableStatus, saveDownload, useSubmit } from '../components/ui';
import { faDigits, isoDateTimeToJalali, isoToJalali } from '../lib/format';
import { useLoad } from '../lib/useLoad';
import { required, v } from '../lib/validate';

const EMPTY: PersonnelInput = { fullName: '', nationalCode: '', mobile: '', personnelCode: '', hireDate: '', priority: 1 };

/** تب «پرسنل شرکت» — US-E1..E3، US-D1. */
export function PersonnelPage() {
  const [companyId, setCompanyId] = useState<number | null>(null);
  return (
    <section className="card">
      <h2>پرسنل شرکت</h2>
      <CompanyPicker value={companyId} onChange={setCompanyId} />
      {companyId ? <PersonnelOfCompany companyId={companyId} /> : <EmptyState title="ابتدا یک شرکت انتخاب کنید.">فهرست پرسنل و امکان معرفی پرسنل پس از انتخاب شرکت نمایش داده می‌شود.</EmptyState>}
    </section>
  );
}

function PersonnelOfCompany({ companyId }: { companyId: number }) {
  const api = useApi();
  const { can } = useAuth();
  const res = { companyId };
  const [term, setTerm] = useState('');
  const [from, setFrom] = useState('');
  const [to, setTo] = useState('');
  const [page, setPage] = useState(1);
  const { data, error, loading, reload } = useLoad(() => api.personnel.search({ companyId, term, hireDateFrom: from || undefined, hireDateTo: to || undefined, page }), [companyId, term, from, to, page]);
  const [editing, setEditing] = useState<{ id: number | null; input: PersonnelInput; rowVersion?: string } | null>(null);
  const [deleting, setDeleting] = useState<PersonnelListItem | null>(null);
  const [selected, setSelected] = useState<number[]>([]);
  const [decision, setDecision] = useState<Decision | null>(null);
  const [imported, setImported] = useState<PersonnelImportResult | null>(null);
  const s = useSubmit();

  const canApprove = can('facility.personnel.approve', res);
  const pending = data?.items.filter((p) => p.status === PersonnelStatus.PendingManager) ?? [];
  const toggle = (id: number) => setSelected(selected.includes(id) ? selected.filter((x) => x !== id) : [...selected, id]);

  const edit = async (p: PersonnelListItem) => {
    const d = await api.personnel.get(p.id);
    setEditing({ id: p.id, rowVersion: d.rowVersion, input: { fullName: d.fullName, nationalCode: d.nationalCode, mobile: d.mobile, personnelCode: d.personnelCode, hireDate: d.hireDate, priority: d.priority } });
  };

  return (
    <>
      <div className="toolbar">
        {can('facility.personnel.create', res) && <button type="button" className="btn" onClick={() => setEditing({ id: null, input: EMPTY })}>افزودن پرسنل</button>}
        {can('facility.personnel.upload', res) && (
          <>
            <button type="button" className="btn ghost" disabled={s.busy}
              onClick={() => void s.submit(async () => saveDownload(await api.personnel.importTemplate()))}>دانلود نمونه فایل</button>
            <label className="btn ghost file-btn">آپلود فایل اکسل پرسنل
              <input aria-label="آپلود فایل اکسل پرسنل" type="file" accept=".xlsx,.xls,.csv" hidden onChange={(e) => {
                const f = e.target.files?.[0];
                if (f) void s.submit(async () => { setImported(await api.personnel.import(companyId, f)); await reload(); });
              }} />
            </label>
          </>
        )}
      </div>
      <p className="muted">ستون‌های فایل: نام و نام خانوادگی، کد ملی، موبایل، کد پرسنلی، تاریخ استخدام، اولویت تخصیص.</p>
      {imported && <Alert kind={imported.rejected ? 'warning' : 'success'}>
        {`${faDigits(imported.accepted)} نفر از ${faDigits(imported.totalRows)} ردیف ثبت شد.`}
        {imported.errors.map((e) => <div key={e.row}>ردیف {faDigits(e.row)}: {e.message}</div>)}
      </Alert>}

      <div className="grid3">
        <Field label="جستجو (نام، کد ملی، موبایل، کد پرسنلی)">{(id) => <input id={id} value={term} onChange={(e) => setTerm(e.target.value)} />}</Field>
        <Field label="از تاریخ استخدام">{(id) => <DateInput id={id} value={from} onChange={setFrom} />}</Field>
        <Field label="تا تاریخ استخدام">{(id) => <DateInput id={id} value={to} onChange={setTo} />}</Field>
      </div>

      {canApprove && pending.length > 0 && (
        <div className="toolbar">
          <span className="muted">{faDigits(pending.length)} نفر در انتظار تأیید شما</span>
          <button type="button" className="btn small" onClick={() => setSelected(pending.map((p) => p.id))}>انتخاب همهٔ در انتظار</button>
          <button type="button" className="btn small" disabled={!selected.length} onClick={() => setDecision(Decision.Approve)}>تأیید گروهی</button>
          <button type="button" className="btn small danger" disabled={!selected.length} onClick={() => setDecision(Decision.Reject)}>رد گروهی</button>
        </div>
      )}

      <Alert>{error ?? s.error}</Alert>
      <div className="table-wrap">
        <table aria-label="پرسنل">
          <thead><tr>{canApprove && <th>انتخاب</th>}<th>اولویت</th><th>نام</th><th>کد ملی</th><th>موبایل</th><th>کد پرسنلی</th><th>تاریخ استخدام</th><th>وضعیت</th><th>ثبت / تصمیم</th><th>عملیات</th></tr></thead>
          <tbody>
            {data?.items.map((p) => (
              <tr key={p.id}>
                {canApprove && <td>{p.status === PersonnelStatus.PendingManager && <input type="checkbox" aria-label={`انتخاب ${p.fullName}`} checked={selected.includes(p.id)} onChange={() => toggle(p.id)} />}</td>}
                <td>{faDigits(p.priority)}</td><td>{p.fullName}</td><td>{faDigits(p.nationalCode)}</td><td>{faDigits(p.mobile)}</td><td>{p.personnelCode}</td><td>{isoToJalali(p.hireDate)}</td>
                <td><PersonnelChip status={p.status} />{p.rejectReason && <div className="hint">علت رد: {p.rejectReason}</div>}</td>
                <td className="small">{isoDateTimeToJalali(p.createdAt)}<br />{p.decidedAt ? isoDateTimeToJalali(p.decidedAt) : '—'}<br />{p.registrar.userName} (کد {faDigits(p.registrar.userCode ?? '')})</td>
                <td className="actions">
                  {!p.isLocked && p.status !== PersonnelStatus.Approved && can('facility.personnel.edit', res) && (
                    <button type="button" className="btn small ghost" onClick={() => void edit(p)}>{p.status === PersonnelStatus.Rejected ? `اصلاح و ارسال دوباره ${p.fullName}` : `ویرایش ${p.fullName}`}</button>
                  )}
                  {!p.isLocked && can('facility.personnel.delete', res) && (
                    <button type="button" className="btn small danger" onClick={() => setDeleting(p)}>حذف {p.fullName}</button>
                  )}
                  {p.isLocked && <span className="muted small">در درخواست وام استفاده شده</span>}
                </td>
              </tr>
            ))}
            <TableStatus loading={loading && !data} empty={!!data && !data.items.length} colSpan={10} title="پرسنلی یافت نشد.">
              {term || from || to ? 'فیلترهای جستجو را تغییر دهید یا پاک کنید.' : 'با «افزودن پرسنل» یا آپلود فایل اکسل، پرسنل این شرکت را معرفی کنید.'}
            </TableStatus>
          </tbody>
        </table>
      </div>
      {data && <Pager page={page} pageSize={data.pageSize} total={data.totalCount} onChange={setPage} />}

      {editing && <PersonnelForm state={editing} companyId={companyId} onClose={() => setEditing(null)} onSaved={async () => { setEditing(null); await reload(); }} />}
      {deleting && <DeletePersonnel person={deleting} onClose={() => setDeleting(null)} onDone={async () => { setDeleting(null); await reload(); }} />}
      {decision && (
        <DecisionModal decision={decision} count={selected.length} reasonType={ReasonType.PersonnelReject} optionalReject onCancel={() => setDecision(null)}
          onConfirm={async ({ reasonId, description }) => {
            await api.personnel.decide({ personnelIds: selected, decision, reasonId, description });
            setDecision(null); setSelected([]); await reload();
          }} />
      )}
    </>
  );
}

function PersonnelForm({ state, companyId, onClose, onSaved }: { state: { id: number | null; input: PersonnelInput; rowVersion?: string }; companyId: number; onClose: () => void; onSaved: () => Promise<void> }) {
  const api = useApi();
  const [f, setF] = useState(state.input);
  const s = useSubmit();
  const set = (p: Partial<PersonnelInput>) => setF({ ...f, ...p });
  const errors = {
    fullName: v.fullName(f.fullName),
    nationalCode: v.nationalCode(f.nationalCode),
    mobile: v.mobile(f.mobile),
    personnelCode: v.personnelCode(f.personnelCode),
    hireDate: required(f.hireDate, 'تاریخ استخدام را به شکل ۱۴۰۵/۰۷/۲۰ وارد کنید.'),
    priority: v.range(f.priority, 1, 999, 'اولویت باید عددی از ۱ تا ۹۹۹ باشد.'),
  };
  const err = (k: keyof typeof errors) => s.fieldError(errors[k]);
  return (
    <Modal title={state.id ? 'ویرایش پرسنل' : 'افزودن پرسنل'} onClose={onClose}>
      <Field label="نام و نام خانوادگی" required error={err('fullName')}>{(id, a) => <input id={id} {...a} value={f.fullName} onChange={(e) => set({ fullName: e.target.value })} />}</Field>
      <Field label="کد ملی" required error={err('nationalCode')} hint="۱۰ رقم، با ارقام لاتین">{(id, a) => <input id={id} {...a} dir="ltr" inputMode="numeric" maxLength={10} value={f.nationalCode} onChange={(e) => set({ nationalCode: e.target.value })} />}</Field>
      <Field label="شماره موبایل" required error={err('mobile')} hint="۱۱ رقم، با ۰۹ شروع می‌شود">{(id, a) => <input id={id} {...a} dir="ltr" inputMode="tel" maxLength={11} value={f.mobile} onChange={(e) => set({ mobile: e.target.value })} />}</Field>
      <Field label="کد پرسنلی" required error={err('personnelCode')}>{(id, a) => <input id={id} {...a} dir="ltr" value={f.personnelCode} onChange={(e) => set({ personnelCode: e.target.value })} />}</Field>
      <Field label="تاریخ استخدام (شمسی)" required error={err('hireDate')}>{(id, a) => <DateInput id={id} a11y={a} value={f.hireDate} onChange={(v) => set({ hireDate: v })} />}</Field>
      <Field label="اولویت تخصیص (عدد کوچک‌تر = اولویت بالاتر)" required error={err('priority')}>{(id, a) => <input id={id} {...a} type="number" min={1} max={999} value={f.priority} onChange={(e) => set({ priority: Number(e.target.value) })} />}</Field>
      <Alert>{s.alertText(errors)}</Alert>
      <div className="actions">
        <button type="button" className="btn" disabled={s.busy} onClick={() => void s.submit(async () => {
          if (state.id) await api.personnel.update(state.id, { ...f, rowVersion: state.rowVersion! });
          else await api.personnel.create(companyId, f);
          await onSaved();
        }, undefined, errors)}>ثبت پرسنل</button>
        <button type="button" className="btn ghost" onClick={onClose}>انصراف</button>
      </div>
    </Modal>
  );
}

function DeletePersonnel({ person, onClose, onDone }: { person: PersonnelListItem; onClose: () => void; onDone: () => Promise<void> }) {
  const api = useApi();
  const [description, setDescription] = useState('');
  const [file, setFile] = useState<File | null>(null);
  const s = useSubmit();
  const errors = { description: v.minText(description, 5, 'درج توضیحات حذف (حداقل ۵ حرف) الزامی است.'), file: required(file, 'الصاق فایل حذف الزامی است.') };
  return (
    <Modal title={`حذف ${person.fullName}`} onClose={onClose}>
      <Field label="توضیحات حذف" required error={s.fieldError(errors.description)}>{(id, a) => <textarea id={id} {...a} value={description} onChange={(e) => setDescription(e.target.value)} />}</Field>
      <Field label="فایل مستند حذف" required error={s.fieldError(errors.file)}>{(id, a) => <input id={id} {...a} type="file" accept=".pdf,.jpg,.png" onChange={(e) => setFile(e.target.files?.[0] ?? null)} />}</Field>
      <Alert>{s.alertText(errors)}</Alert>
      <div className="actions">
        <button type="button" className="btn danger" disabled={s.busy} onClick={() => void s.submit(async () => { await api.personnel.remove(person.id, description, file); await onDone(); }, undefined, errors)}>ثبت حذف</button>
        <button type="button" className="btn ghost" onClick={onClose}>انصراف</button>
      </div>
    </Modal>
  );
}
