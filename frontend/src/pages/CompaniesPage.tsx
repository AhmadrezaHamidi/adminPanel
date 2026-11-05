import { useEffect, useState } from 'react';
import { useApi } from '../api/ApiContext';
import { ReasonType, type CompanyDetails, type CompanyListItem, type CreateCompanyInput, type Plan } from '../api/types';
import { useAuth } from '../auth/AuthContext';
import { Alert, Can, CompanyChip, CompanyPicker, DateInput, EmptyState, Field, Loading, Modal, Money, MoneyInput, Pager, TableStatus, saveDownload, useReasons, useSubmit } from '../components/ui';
import { faDigits, isoToJalali } from '../lib/format';
import { useLoad } from '../lib/useLoad';
import { required, v } from '../lib/validate';

const registrarText = (c: CompanyListItem) =>
  `${c.registrar.branchName ?? ''} کد ${faDigits(c.registrar.branchCode ?? '')} — ${c.registrar.userName} (کد ${faDigits(c.registrar.userCode ?? '')})`;

/** تب «مدیریت شرکت‌ها» — US-B1..B6، US-A5. */
export function CompaniesPage() {
  const api = useApi();
  const { can } = useAuth();
  const [term, setTerm] = useState('');
  const [query, setQuery] = useState('');
  const [page, setPage] = useState(1);
  const { data, error, loading, reload } = useLoad(() => api.companies.search({ term: query, page, pageSize: 100 }), [query, page]);
  const [showForm, setShowForm] = useState(false);
  const [editing, setEditing] = useState<CompanyDetails | null>(null);
  const [removing, setRemoving] = useState<CompanyListItem | null>(null);
  const [cancelling, setCancelling] = useState<CompanyListItem | null>(null);
  const [details, setDetails] = useState<CompanyDetails | null>(null);
  const [balanceCompany, setBalanceCompany] = useState<number | null>(null);

  return (
    <>
      <section className="card">
        <div className="card-head">
          <h2>فهرست شرکت‌های ثبت‌شده {data && `(${faDigits(data.activeCount)} شرکت فعال از ${faDigits(data.registeredCount)} شرکت ثبت‌شده)`}</h2>
          <Can perm="facility.companies.create">
            <button type="button" className="btn" onClick={() => setShowForm(true)}>+ ثبت شرکت جدید</button>
          </Can>
        </div>
        <form className="inline" onSubmit={(e) => { e.preventDefault(); setPage(1); setQuery(term); }} role="search">
          <input aria-label="جستجوی شرکت (نام، شناسه ملی، شماره تفاهم‌نامه)" placeholder="نام، شناسه ملی یا شماره تفاهم‌نامه" value={term} onChange={(e) => setTerm(e.target.value)} />
          <button type="submit" className="btn small">جستجو</button>
        </form>
        <Alert>{error}</Alert>
        {showForm && <CompanyForm onClose={() => setShowForm(false)} onSaved={async () => { setShowForm(false); await reload(); }} />}
        {editing && <CompanyForm key={editing.id} initial={editing} onClose={() => setEditing(null)} onSaved={async () => { setEditing(null); setDetails(null); await reload(); }} />}
        <div className="table-wrap">
          <table aria-label="شرکت‌ها">
            <thead><tr><th>نام شرکت</th><th>شناسه ملی</th><th>شماره تفاهم‌نامه</th><th>تاریخ قرارداد</th><th>تعداد طرح</th><th>ثبت‌کننده</th><th>وضعیت قرارداد</th><th>عملیات</th></tr></thead>
            <tbody>
              {data?.page.items.map((c) => (
                <tr key={c.id}>
                  <td>{c.name}</td><td>{faDigits(c.nationalId)}</td><td>{c.agreementNumber}</td><td>{isoToJalali(c.contractDate)}</td>
                  <td>{faDigits(c.planCount)}</td><td className="small">{registrarText(c)}</td><td><CompanyChip status={c.status} /></td>
                  <td className="actions">
                    <button type="button" className="btn small ghost" onClick={async () => setDetails(await api.companies.get(c.id))}>جزئیات {c.name}</button>
                    {c.status === 1 && can('facility.companies.edit', { branchCode: c.branchCode, companyId: c.id }) && (
                      <button type="button" className="btn small ghost" onClick={async () => { setShowForm(false); setEditing(await api.companies.get(c.id)); }}>ویرایش {c.name}</button>
                    )}
                    {can('facility.companies.delete', { branchCode: c.branchCode, companyId: c.id }) && (
                      <button type="button" className="btn small danger" onClick={() => setRemoving(c)}>حذف {c.name}</button>
                    )}
                    {c.status === 1 && can('facility.companies.contract.cancel', { branchCode: c.branchCode, companyId: c.id }) && (
                      <button type="button" className="btn small danger" onClick={() => setCancelling(c)}>لغو قرارداد {c.name}</button>
                    )}
                  </td>
                </tr>
              ))}
              <TableStatus loading={loading && !data} empty={!!data && !data.page.items.length} colSpan={8} title="شرکتی یافت نشد.">
                {query ? 'عبارت جستجو را تغییر دهید یا پاک کنید.' : 'هنوز شرکتی در دامنهٔ شما ثبت نشده است.'}
              </TableStatus>
            </tbody>
          </table>
        </div>
        {data && <Pager page={page} pageSize={data.page.pageSize} total={data.page.totalCount} onChange={setPage} />}
      </section>

      {details && <CompanyDetailsCard company={details} onClose={() => setDetails(null)} />}

      <section className="card">
        <h2>میانگین موجودی حساب جاری — ماه‌های سال جاری قرارداد</h2>
        <p className="muted">ستون اول دستی وارد می‌شود؛ مانده اعتبار تا هر ماه بر اساس وام‌های تخصیص‌یافته محاسبه می‌شود.</p>
        <CompanyPicker value={balanceCompany} onChange={setBalanceCompany} />
        {balanceCompany ? <Balances companyId={balanceCompany} /> : <EmptyState title="ابتدا یک شرکت انتخاب کنید.">میانگین موجودی و مستندات هر ماه پس از انتخاب شرکت نمایش داده می‌شود.</EmptyState>}
      </section>

      {cancelling && <CancelModal company={cancelling} onClose={() => setCancelling(null)} onDone={async () => { setCancelling(null); await reload(); }} />}
      {removing && <DeleteModal company={removing} onClose={() => setRemoving(null)} onDone={async () => { setRemoving(null); setDetails(null); await reload(); }} />}
    </>
  );
}

function CompanyDetailsCard({ company: c, onClose }: { company: CompanyDetails; onClose: () => void }) {
  const api = useApi();
  const s = useSubmit();
  return (
    <section className="card" aria-label={`جزئیات ${c.name}`}>
      <div className="card-head"><h2>جزئیات قرارداد {c.name}</h2><button type="button" className="btn ghost small" onClick={onClose}>بستن</button></div>
      <dl className="details">
        <dt>شناسه ملی</dt><dd>{faDigits(c.nationalId)}</dd>
        <dt>شماره تفاهم‌نامه</dt><dd>{c.agreementNumber}</dd>
        <dt>شماره حساب</dt><dd>{faDigits(c.accountNumber)}</dd>
        <dt>تاریخ قرارداد</dt><dd>{isoToJalali(c.contractDate)}</dd>
        <dt>روز افتتاح حساب</dt><dd>{isoToJalali(c.accountOpeningDate)}</dd>
        <dt>دریافت حقوق از سپه</dt><dd>{c.salaryFromSepah ? 'بله' : 'خیر'}</dd>
        <dt>طرح‌ها</dt><dd>{c.plans.map((p) => p.title).join('، ')}</dd>
        <dt>ثبت‌کننده</dt><dd>{c.registrar.userName} (کد {faDigits(c.registrar.userCode ?? '')}) — {c.registrar.branchName} کد {faDigits(c.registrar.branchCode ?? '')}</dd>
        <dt>وضعیت</dt><dd><CompanyChip status={c.status} /></dd>
        <dt>فایل تفاهم‌نامه</dt>
        <dd>{c.agreementFile
          ? <button type="button" className="btn small ghost" onClick={() => void s.submit(async () => saveDownload(await api.companies.agreementFile(c.id)))}>دانلود {c.agreementFile.fileName}</button>
          : '—'}</dd>
        {c.cancellation && (<><dt>لغو</dt><dd>{isoToJalali(c.cancellation.cancelDate)} — {c.cancellation.reason} — {c.cancellation.description}</dd></>)}
      </dl>
      <Alert>{s.error}</Alert>
    </section>
  );
}

/** ثبت شرکت جدید؛ با initial همان فرم برای ویرایش (شناسهٔ ملی و شعبه ثابت می‌مانند). */
function CompanyForm({ onClose, onSaved, initial }: { onClose: () => void; onSaved: () => Promise<void>; initial?: CompanyDetails }) {
  const api = useApi();
  const [plans, setPlans] = useState<Plan[]>([]);
  const [maxPlans, setMaxPlans] = useState(5);
  const [f, setF] = useState<CreateCompanyInput>(initial
    ? { schemeId: initial.schemeId, name: initial.name, nationalId: initial.nationalId, agreementNumber: initial.agreementNumber, accountNumber: initial.accountNumber,
        contractDate: initial.contractDate, accountOpeningDate: initial.accountOpeningDate, salaryFromSepah: initial.salaryFromSepah, planIds: initial.plans.map((p) => p.planId), agreementFile: null }
    : { schemeId: 1, name: '', nationalId: '', agreementNumber: '', accountNumber: '', contractDate: '', accountOpeningDate: '', salaryFromSepah: true, planIds: [], agreementFile: null });
  const title = initial ? `ویرایش شرکت ${initial.name}` : 'ثبت شرکت جدید';
  const s = useSubmit();
  useEffect(() => {
    api.basicInfo.plans(1).then(setPlans).catch(() => setPlans([]));
    api.basicInfo.get(1).then((b) => setMaxPlans(b.maxPlansPerCompany)).catch(() => undefined);
  }, [api]);
  const set = (patch: Partial<CreateCompanyInput>) => setF({ ...f, ...patch });
  const errors = {
    name: v.companyName(f.name),
    nationalId: v.companyNationalId(f.nationalId),
    accountNumber: v.accountNumber(f.accountNumber),
    plans: f.planIds.length ? null : 'حداقل یک طرح باید انتخاب شود.',
  };
  const err = (k: keyof typeof errors) => s.fieldError(errors[k]);
  const togglePlan = (id: number) => {
    if (f.planIds.includes(id)) set({ planIds: f.planIds.filter((x) => x !== id) });
    else if (f.planIds.length >= maxPlans) s.setError(`طبق دستورالعمل، حداکثر ${faDigits(maxPlans)} طرح قابل انتخاب است.`);
    else set({ planIds: [...f.planIds, id] });
  };
  return (
    <form className="subcard" aria-label={title} noValidate onSubmit={(e) => {
      e.preventDefault();
      void s.submit(async () => {
        if (initial) {
          const { schemeId: _s, nationalId: _n, branchCode: _b, ...rest } = f;
          await api.companies.update(initial.id, { ...rest, rowVersion: initial.rowVersion });
        } else await api.companies.create(f);
        await onSaved();
      }, undefined, errors);
    }}>
      <h3>{title}</h3>
      <div className="grid3">
        <Field label="نام شرکت" required error={err('name')}>{(id, a) => <input id={id} {...a} value={f.name} onChange={(e) => set({ name: e.target.value })} />}</Field>
        <Field label="شناسه ملی شرکت" required error={err('nationalId')} hint="۱۱ رقم">{(id, a) => <input id={id} {...a} dir="ltr" inputMode="numeric" maxLength={11} value={f.nationalId} disabled={!!initial} onChange={(e) => set({ nationalId: e.target.value })} />}</Field>
        <Field label="شماره تفاهم‌نامه منعقده">{(id) => <input id={id} dir="ltr" value={f.agreementNumber} onChange={(e) => set({ agreementNumber: e.target.value })} />}</Field>
        <Field label="شماره حساب شرکت" required error={err('accountNumber')} hint="۸ تا ۲۴ رقم">{(id, a) => <input id={id} {...a} dir="ltr" inputMode="numeric" value={f.accountNumber} onChange={(e) => set({ accountNumber: e.target.value })} />}</Field>
        <Field label="تاریخ انعقاد قرارداد (شمسی)">{(id) => <DateInput id={id} value={f.contractDate} onChange={(v) => set({ contractDate: v })} />}</Field>
        <Field label="روز افتتاح حساب سپرده (شمسی)">{(id) => <DateInput id={id} value={f.accountOpeningDate} onChange={(v) => set({ accountOpeningDate: v })} />}</Field>
        <Field label="دریافت حقوق پرسنل از بانک سپه؟">
          {(id) => <select id={id} value={f.salaryFromSepah ? 'yes' : 'no'} onChange={(e) => set({ salaryFromSepah: e.target.value === 'yes' })}><option value="yes">بله</option><option value="no">خیر</option></select>}
        </Field>
        <Field label={initial ? 'فایل تفاهم‌نامهٔ جدید (اختیاری)' : 'فایل تفاهم‌نامه'}>{(id) => <input id={id} type="file" accept=".pdf,.jpg,.jpeg,.png,.zip" onChange={(e) => set({ agreementFile: e.target.files?.[0] ?? null })} />}</Field>
      </div>
      <h4>انتخاب طرح‌های مندرج در قرارداد <span className="muted">({faDigits(f.planIds.length)} از حداکثر {faDigits(maxPlans)} طرح انتخاب شده)</span></h4>
      <div className="plan-pick">
        {plans.map((p) => (
          <label key={p.id}><input type="checkbox" checked={f.planIds.includes(p.id)} onChange={() => togglePlan(p.id)} /> {p.title} — {faDigits(p.usablePercent)}٪ میانگین</label>
        ))}
      </div>
      {err('plans') && <div className="field-error">{errors.plans}</div>}
      <Alert>{s.alertText(errors)}</Alert>
      <div className="actions"><button type="submit" className="btn" disabled={s.busy}>{initial ? 'ذخیرهٔ تغییرات' : 'ثبت شرکت'}</button><button type="button" className="btn ghost" onClick={onClose}>انصراف</button></div>
    </form>
  );
}

function CancelModal({ company, onClose, onDone }: { company: CompanyListItem; onClose: () => void; onDone: () => Promise<void> }) {
  const api = useApi();
  const reasons = useReasons(ReasonType.ContractCancel);
  const [date, setDate] = useState('');
  const [reasonId, setReasonId] = useState<number | null>(null);
  const [description, setDescription] = useState('');
  const [file, setFile] = useState<File | null>(null);
  const s = useSubmit();
  const errors = {
    date: required(date, 'تاریخ لغو را به شکل ۱۴۰۵/۰۷/۲۰ وارد کنید.'),
    reason: required(reasonId, 'انتخاب دلیل لغو الزامی است.'),
    description: v.minText(description, 5, 'درج دلیل (حداقل ۵ حرف) الزامی است.'),
    file: required(file, 'الصاق فایل نامه الزامی است.'),
  };
  const err = (k: keyof typeof errors) => s.fieldError(errors[k]);
  return (
    <Modal title={`لغو قرارداد ${company.name}`} onClose={onClose}>
      <Field label="تاریخ لغو (شمسی)" required error={err('date')}>{(id, a) => <DateInput id={id} a11y={a} value={date} onChange={setDate} />}</Field>
      <Field label="دلیل لغو" required error={err('reason')}>
        {(id, a) => <select id={id} {...a} value={reasonId ?? ''} onChange={(e) => setReasonId(e.target.value ? Number(e.target.value) : null)}>
          <option value="">— انتخاب کنید —</option>{reasons.map((r) => <option key={r.id} value={r.id}>{r.title}</option>)}
        </select>}
      </Field>
      <Field label="توضیحات" required error={err('description')}>{(id, a) => <textarea id={id} {...a} value={description} onChange={(e) => setDescription(e.target.value)} />}</Field>
      <Field label="فایل نامهٔ لغو" required error={err('file')}>{(id, a) => <input id={id} {...a} type="file" accept=".pdf,.jpg,.jpeg,.png" onChange={(e) => setFile(e.target.files?.[0] ?? null)} />}</Field>
      <Alert>{s.alertText(errors)}</Alert>
      <div className="actions">
        <button type="button" className="btn danger" disabled={s.busy}
          onClick={() => void s.submit(async () => { await api.companies.cancel(company.id, { cancelDate: date, reasonId: reasonId ?? 0, description, letterFile: file }); await onDone(); }, undefined, errors)}>
          ثبت لغو قرارداد
        </button>
        <button type="button" className="btn ghost" onClick={onClose}>انصراف</button>
      </div>
    </Modal>
  );
}

/** حذف شرکت (فقط ادمین): توضیح الزامی؛ با وام تأییدشده یا در جریان رد می‌شود. */
function DeleteModal({ company, onClose, onDone }: { company: CompanyListItem; onClose: () => void; onDone: () => Promise<void> }) {
  const api = useApi();
  const [description, setDescription] = useState('');
  const s = useSubmit();
  return (
    <Modal title={`حذف ${company.name}`} onClose={onClose}>
      <p className="muted">شرکت حذف‌شده در داشبورد «شرکت‌های حذف‌شده» باقی می‌ماند.</p>
      <Field label="دلیل حذف">{(id) => <textarea id={id} value={description} onChange={(e) => setDescription(e.target.value)} maxLength={500} />}</Field>
      <Alert>{s.error}</Alert>
      <div className="actions">
        <button type="button" className="btn danger" disabled={s.busy} onClick={() => void s.submit(async () => {
          if (description.trim().length < 5) throw new Error('درج دلیل حذف (حداقل ۵ حرف) الزامی است.');
          await api.companies.remove(company.id, description.trim());
          await onDone();
        })}>ثبت حذف</button>
        <button type="button" className="btn ghost" onClick={onClose}>انصراف</button>
      </div>
    </Modal>
  );
}

function Balances({ companyId }: { companyId: number }) {
  const api = useApi();
  const { can } = useAuth();
  const company = useLoad(() => api.companies.get(companyId), [companyId]);
  const { data, error, reload } = useLoad(() => api.companies.balances(companyId), [companyId]);
  const [values, setValues] = useState<Record<string, number | null>>({});
  const s = useSubmit();
  useEffect(() => { if (data) setValues(Object.fromEntries(data.months.map((m) => [m.month, m.averageBalance ?? null]))); }, [data]);
  if (error) return <Alert>{error}</Alert>;
  if (!data || !company.data) return <Loading label="در حال بارگذاری میانگین موجودی…" />;
  const res = { branchCode: company.data.branchCode, companyId };
  const editable = can('facility.companies.balance.edit', res);
  return (
    <>
      <div className="table-wrap">
        <table aria-label="میانگین موجودی">
          <thead><tr><th>ماه</th><th>میانگین موجودی (ریال)</th><th>مانده اعتبار تا این ماه</th><th>اعتبار مصرف‌شده</th><th>مستندات</th></tr></thead>
          <tbody>
            {data.months.map((m) => (
              <tr key={m.month}>
                <td>{faDigits(m.month)}</td>
                <td>
                  <MoneyInput label={`میانگین ${m.month}`} value={values[m.month] ?? null} disabled={!editable} onChange={(v) => setValues({ ...values, [m.month]: v })} />
                  {m.averageBalance != null && !m.hasDocuments && <div className="hint warn">برای این میانگین مستندی پیوست نشده است.</div>}
                </td>
                <td><Money value={m.remainingCredit} /></td>
                <td><Money value={m.usedCredit ?? 0} /></td>
                <td>{faDigits(m.documentCount)}</td>
              </tr>
            ))}
            <TableStatus loading={false} empty={!data.months.length} colSpan={4} title="ماهی برای سال جاری قرارداد وجود ندارد." />
          </tbody>
        </table>
      </div>
      <Alert>{s.error}</Alert>
      <Alert kind="success">{s.message}</Alert>
      {editable && (
        <button type="button" className="btn" disabled={s.busy} onClick={() => {
          if (!window.confirm('میانگین‌های واردشده ذخیره شود؟')) return;
          void s.submit(async () => {
            await api.companies.saveBalances(companyId, Object.entries(values).map(([month, averageBalance]) => ({ month, averageBalance })), data.rowVersion);
            await reload();
          }, 'میانگین‌ها ذخیره شد.');
        }}>ذخیره میانگین‌ها</button>
      )}
      <Documents companyId={companyId} resource={res} months={data.months.map((m) => m.month)} onChanged={reload} />
    </>
  );
}

function Documents({ companyId, resource, months, onChanged }: { companyId: number; resource: { branchCode: string; companyId: number }; months: string[]; onChanged: () => Promise<void> }) {
  const api = useApi();
  const { can } = useAuth();
  const types = useReasons(ReasonType.DocumentType);
  const docs = useLoad(() => (can('facility.companies.documents.view', resource) ? api.companies.documents(companyId) : Promise.resolve([])), [companyId]);
  const [month, setMonth] = useState(months[0]);
  const [typeId, setTypeId] = useState<number | null>(null);
  const [description, setDescription] = useState('');
  const [files, setFiles] = useState<File[]>([]);
  const s = useSubmit();
  const errors = { type: required(typeId, 'نوع مستند را انتخاب کنید.'), files: files.length ? null : 'حداقل یک فایل مستند انتخاب کنید.' };
  if (!can('facility.companies.documents.view', resource)) return null;
  return (
    <div className="subcard" aria-label="مستندات میانگین">
      <h3>مستندات میانگین موجودی</h3>
      <p className="muted">فرمت‌های مجاز: PDF، تصویر، Word، Excel، ZIP — حداکثر ۵ مگابایت برای هر فایل.</p>
      {docs.loading && !docs.data && <Loading label="در حال بارگذاری مستندات…" />}
      <ul>
        {docs.data?.map((d) => (
          <li key={d.id}>
            <button type="button" className="btn small ghost" onClick={() => void s.submit(async () => saveDownload(await api.companies.downloadDocument(companyId, d.id)))}>دانلود {d.file.fileName}</button>
            {' '}— {d.documentType} — {faDigits(d.month ?? '')} — {d.file.uploadedBy}
            {can('facility.companies.documents.delete', resource) && (
              <button type="button" className="btn small ghost" onClick={() => void s.submit(async () => { await api.companies.deleteDocument(companyId, d.id); await docs.reload(); await onChanged(); })}>حذف {d.file.fileName}</button>
            )}
          </li>
        ))}
      </ul>
      {docs.data && !docs.data.length && <EmptyState title="مستندی ثبت نشده است.">برای هر ماه، صورت‌حساب یا گواهی میانگین را الصاق کنید.</EmptyState>}
      {can('facility.companies.documents.upload', resource) && (
        <div className="grid3">
          <Field label="ماه">{(id) => <select id={id} value={month} onChange={(e) => setMonth(e.target.value)}>{months.map((m) => <option key={m} value={m}>{faDigits(m)}</option>)}</select>}</Field>
          <Field label="نوع مستند" required error={s.fieldError(errors.type)}>{(id, a) => <select id={id} {...a} value={typeId ?? ''} onChange={(e) => setTypeId(e.target.value ? Number(e.target.value) : null)}><option value="">— انتخاب کنید —</option>{types.map((t) => <option key={t.id} value={t.id}>{t.title}</option>)}</select>}</Field>
          <Field label="توضیح مستند">{(id) => <input id={id} value={description} onChange={(e) => setDescription(e.target.value)} />}</Field>
          <Field label="فایل‌های مستند" required error={s.fieldError(errors.files)}>{(id, a) => <input id={id} {...a} type="file" multiple onChange={(e) => setFiles([...(e.target.files ?? [])])} />}</Field>
          <button type="button" className="btn" disabled={s.busy} onClick={() => void s.submit(async () => {
            await api.companies.uploadDocuments(companyId, { month, documentTypeId: typeId!, description, files });
            setFiles([]); await docs.reload(); await onChanged();
          }, 'مستند الصاق شد.', errors)}>الصاق مستند</button>
        </div>
      )}
      <Alert>{s.alertText(errors)}</Alert>
      <Alert kind="success">{s.message}</Alert>
    </div>
  );
}
