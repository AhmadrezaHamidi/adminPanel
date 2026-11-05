import { useEffect, useState } from 'react';
import { useApi } from '../api/ApiContext';
import { ReasonType, type BasicInfo, type Reason } from '../api/types';
import { useAuth } from '../auth/AuthContext';
import { Alert, Can, Field, Loading, useSubmit } from '../components/ui';
import { faDigits } from '../lib/format';
import { useLoad } from '../lib/useLoad';

const NUMBER_FIELDS: [keyof BasicInfo, string][] = [
  ['qardHasanRate', 'نرخ تسهیلات قرض‌الحسنه (درصد)'],
  ['salaryFromSepahMultiplierYes', 'ضریب دریافت حقوق از بانک سپه — بله'],
  ['salaryFromSepahMultiplierNo', 'ضریب دریافت حقوق از بانک سپه — خیر'],
  ['contractDurationMonths', 'مدت قرارداد (ماه)'],
  ['graceMonthsAfterExpiry', 'مهلت استفاده از مانده اعتبار پس از انقضا (ماه)'],
  ['maxPlansPerCompany', 'حداکثر تعداد طرح قابل انتخاب برای هر شرکت'],
  ['personnelIntroductionDelayMonths', 'مهلت مجاز شدن معرفی پرسنل پس از انعقاد قرارداد (ماه)'],
  ['waitingPeriodDays', 'دورهٔ انتظار معرفی به بانک (روز)'],
];

/** US-A2 — اطلاعات پایهٔ طرح (فقط ادمین ویرایش می‌کند). */
export function BasicInfoPage() {
  const api = useApi();
  const { can } = useAuth();
  const editable = can('facility.basic-info.edit');
  const { data, error, reload } = useLoad(() => api.basicInfo.get(1), []);
  const [form, setForm] = useState<BasicInfo | null>(null);
  const s = useSubmit();
  useEffect(() => { if (data) setForm(data); }, [data]);
  if (error) return <Alert>{error}</Alert>;
  if (!form) return <Loading />;

  const set = (patch: Partial<BasicInfo>) => setForm({ ...form, ...patch });
  const usable = (term: number, type: 1 | 2, rate: number) => form.usableTable.find((u) => u.termMonths === term && u.contractType === type && u.rate === rate);
  const columns: [1 | 2, number][] = [[1, form.qardHasanRate], ...form.murabahaRates.map((r) => [2, r] as [2, number])];

  return (
    <section className="card">
      <h2>اطلاعات پایه طرح نگین میثاق</h2>
      <p className="muted">همهٔ محاسبات اعتبار پنل از همین مقادیر خوانده می‌شود.{!editable && ' (فقط مشاهده)'}</p>
      <div className="grid3">
        {NUMBER_FIELDS.map(([key, label]) => (
          <Field key={key} label={label}>
            {(id) => <input id={id} type="number" step="any" dir="ltr" disabled={!editable} value={form[key] as number}
              onChange={(e) => set({ [key]: Number(e.target.value) } as Partial<BasicInfo>)} />}
          </Field>
        ))}
      </div>
      <label className="check-row">
        <input type="checkbox" disabled={!editable} checked={form.digitalApprovalEnabled}
          onChange={(e) => set({ digitalApprovalEnabled: e.target.checked })} />
        {' '}مرحلهٔ «تأیید شعبهٔ دیجیتال» بعد از تأیید اعتبارات فعال است
      </label>
      <p className="hint">وقتی فعال است، درخواستِ تأییدشده در اعتبارات تا تصمیم شعبهٔ دیجیتال «در انتظار تأیید شعبهٔ دیجیتال» می‌ماند.</p>
      <h3>جدول درصد قابل استفاده از میانگین</h3>
      <div className="table-wrap">
        <table>
          <thead><tr><th>مدت \ نرخ</th>{columns.map(([t, r]) => <th key={`${t}-${r}`}>{t === 1 ? 'قرض‌الحسنه' : 'مرابحه'} {faDigits(r)}٪</th>)}</tr></thead>
          <tbody>
            {form.repaymentTermsMonths.map((term) => (
              <tr key={term}>
                <th>{faDigits(term)} ماهه</th>
                {columns.map(([t, r]) => (
                  <td key={`${t}-${r}`}>
                    <input aria-label={`درصد ${term} ماهه ${t === 1 ? 'قرض‌الحسنه' : 'مرابحه'} ${r}`} type="number" step="0.1" dir="ltr" disabled={!editable}
                      value={usable(term, t, r)?.usablePercent ?? ''}
                      onChange={(e) => set({ usableTable: form.usableTable.map((u) => (u === usable(term, t, r) ? { ...u, usablePercent: Number(e.target.value) } : u)) })} />
                  </td>
                ))}
              </tr>
            ))}
          </tbody>
        </table>
      </div>
      <Alert>{s.error}</Alert>
      <Alert kind="success">{s.message}</Alert>
      <Can perm="facility.basic-info.edit">
        <button type="button" className="btn" disabled={s.busy}
          onClick={() => void s.submit(async () => { setForm(await api.basicInfo.update(1, form)); await reload(); }, 'تنظیمات پایه ذخیره شد.')}>
          ذخیره تنظیمات پایه
        </button>
      </Can>
      <ReasonList type={ReasonType.ContractCancel} title="دلایل لغو قرارداد" />
      <ReasonList type={ReasonType.LoanReject} title="دلایل رد درخواست وام" />
      <ReasonList type={ReasonType.RemoteGrantDenied} title="دلایل عدم اعطای تسهیلات غیرحضوری" />
      <ReasonList type={ReasonType.LoanCancel} title="دلایل لغو درخواست وام" />
      <ReasonList type={ReasonType.PersonnelReject} title="دلایل رد پرسنل معرفی‌شده" />
      <ReasonList type={ReasonType.DocumentType} title="انواع مستند میانگین موجودی" />
    </section>
  );
}

function ReasonList({ type, title }: { type: ReasonType; title: string }) {
  const api = useApi();
  const [list, setList] = useState<Reason[]>([]);
  const [text, setText] = useState('');
  const s = useSubmit();
  const load = () => api.basicInfo.reasons(type).then(setList);
  useEffect(() => { void load(); }, []); // eslint-disable-line react-hooks/exhaustive-deps
  return (
    <div className="reason-box">
      <h3>{title}</h3>
      <ul>
        {list.map((r) => (
          <li key={r.id}>{r.title}
            <Can perm="facility.basic-info.edit">
              <button type="button" className="btn small ghost" onClick={() => void s.submit(async () => { await api.basicInfo.deleteReason(r.id); await load(); })}>حذف</button>
            </Can>
          </li>
        ))}
      </ul>
      <Can perm="facility.basic-info.edit">
        <div className="inline">
          <input aria-label={`دلیل جدید — ${title}`} value={text} onChange={(e) => setText(e.target.value)} />
          <button type="button" className="btn small" onClick={() => void s.submit(async () => { await api.basicInfo.createReason(type, text); setText(''); await load(); })}>+ افزودن دلیل جدید</button>
        </div>
      </Can>
      <Alert>{s.error}</Alert>
    </div>
  );
}
