import { useApi } from '../api/ApiContext';
import type { ExportReport } from '../api/types';
import { Alert, Can, Money, saveDownload } from '../components/ui';
import { faDigits, fmt } from '../lib/format';
import { useLoad } from '../lib/useLoad';

const EXPORTS: [ExportReport, string][] = [['Companies', 'خروجی شرکت‌ها'], ['Personnel', 'خروجی پرسنل همه شرکت‌ها'], ['LoanRequests', 'خروجی همه درخواست‌های وام'], ['MonthlyAverages', 'خروجی میانگین‌های ماهانه'], ['RemovedCompanies', 'خروجی شرکت‌های حذف‌شده']];

/** تب «داشبورد مدیریتی» — US-C3، B9، D7؛ همه چیز در دامنهٔ کاربر. */
export function DashboardPage() {
  const api = useApi();
  const { data, error } = useLoad(() => api.dashboard.get(), []);
  if (error) return <Alert>{error}</Alert>;
  if (!data) return <p>در حال بارگذاری…</p>;
  const max = Math.max(1, ...data.creditVsAllocated.flatMap((c) => [c.createdCredit, c.allocated]));
  return (
    <>
      <section className="kpis" aria-label="شاخص‌ها">
        <div className="kpi"><div className="muted">تعداد شرکت‌های فعال</div><strong data-testid="kpi-active">{faDigits(data.kpis.activeCompanies)}</strong></div>
        <div className="kpi"><div className="muted">تعداد کل درخواست‌ها</div><strong data-testid="kpi-requests">{faDigits(data.kpis.totalRequests)}</strong></div>
        <div className="kpi"><div className="muted">جمع مبلغ تأییدشده</div><Money value={data.kpis.approvedAmount} /></div>
        <div className="kpi"><div className="muted">جمع مبلغ در انتظار تأیید</div><Money value={data.kpis.pendingAmount} /></div>
      </section>
      <section className="card">
        <h2>وضعیت درخواست‌ها</h2>
        <p>تأییدشده ({faDigits(data.requestStatus.approved)}) — در انتظار ({faDigits(data.requestStatus.pending)}) — ردشده ({faDigits(data.requestStatus.rejected)})</p>
        <h2>اعتبار ایجادشده در مقابل تخصیص‌یافته</h2>
        <div className="bars" aria-label="اعتبار در برابر تخصیص">
          {data.creditVsAllocated.map((c) => (
            <div key={c.groupId} className="bar-row">
              <span className="bar-label">{c.groupTitle}</span>
              <div className="bar"><div className="bar-fill created" style={{ width: `${(c.createdCredit / max) * 100}%` }} title={fmt(c.createdCredit)} /></div>
              <div className="bar"><div className="bar-fill alloc" style={{ width: `${(c.allocated / max) * 100}%` }} title={fmt(c.allocated)} /></div>
            </div>
          ))}
        </div>
        <h2>سهم هر طرح از تعداد درخواست‌ها</h2>
        <ul>{data.planShare.map((p) => <li key={p.planId}>{p.planTitle}: {faDigits(p.requestCount)}</li>)}</ul>
        <h2>تفاهم‌نامه‌های منعقدشده به تفکیک ماه</h2>
        <ul>{data.contractsByMonth.map((m) => <li key={m.month}>{faDigits(m.month)}: {faDigits(m.companyCount)} شرکت — {m.companyNames.join('، ')}</li>)}</ul>
        <h2>شرکت‌های حذف‌شده/لغوشده</h2>
        <ul>{data.removedCompanies.length ? data.removedCompanies.map((c) => <li key={c.companyId}>{c.companyName}</li>) : <li className="muted">شرکت حذف‌شده‌ای وجود ندارد.</li>}</ul>
      </section>
      <Can perm="facility.dashboard.export">
        <section className="card">
          <h2>گزارش‌های خروجی (CSV)</h2>
          <div className="toolbar">{EXPORTS.map(([r, t]) => <button key={r} type="button" className="btn ghost" onClick={async () => saveDownload(await api.dashboard.export(r))}>{t}</button>)}</div>
        </section>
      </Can>
    </>
  );
}
