import { useApi } from '../api/ApiContext';
import type { ExportReport } from '../api/types';
import { IconBuilding, IconCheckCircle, IconClock, IconWallet } from '../components/icons';
import { Alert, Can, EmptyState, Loading, Money, saveDownload } from '../components/ui';
import { faDigits, fmt } from '../lib/format';
import { useLoad } from '../lib/useLoad';

const EXPORTS: [ExportReport, string][] = [['Companies', 'خروجی شرکت‌ها'], ['Personnel', 'خروجی پرسنل همه شرکت‌ها'], ['LoanRequests', 'خروجی همه درخواست‌های وام'], ['MonthlyAverages', 'خروجی میانگین‌های ماهانه'], ['RemovedCompanies', 'خروجی شرکت‌های حذف‌شده']];

/** تب «داشبورد مدیریتی» — US-C3، B9، D7؛ همه چیز در دامنهٔ کاربر. */
export function DashboardPage() {
  const api = useApi();
  const { data, error } = useLoad(() => api.dashboard.get(), []);
  if (error) return <Alert>{error}</Alert>;
  if (!data) return <Loading />;
  const max = Math.max(1, ...data.creditVsAllocated.flatMap((c) => [c.createdCredit, c.allocated]));
  const total = Math.max(1, data.requestStatus.approved + data.requestStatus.pending + data.requestStatus.rejected);
  return (
    <>
      <section className="kpis" aria-label="شاخص‌ها">
        <div className="kpi"><span className="kpi-icon tone-primary"><IconBuilding size={20} /></span><div><div className="muted">تعداد شرکت‌های فعال</div><strong data-testid="kpi-active">{faDigits(data.kpis.activeCompanies)}</strong></div></div>
        <div className="kpi"><span className="kpi-icon tone-info"><IconWallet size={20} /></span><div><div className="muted">تعداد کل درخواست‌ها</div><strong data-testid="kpi-requests">{faDigits(data.kpis.totalRequests)}</strong></div></div>
        <div className="kpi"><span className="kpi-icon tone-ok"><IconCheckCircle size={20} /></span><div><div className="muted">جمع مبلغ تأییدشده</div><Money value={data.kpis.approvedAmount} /></div></div>
        <div className="kpi"><span className="kpi-icon tone-warn"><IconClock size={20} /></span><div><div className="muted">جمع مبلغ در انتظار تأیید</div><Money value={data.kpis.pendingAmount} /></div></div>
      </section>
      <div className="dash-grid">
        <section className="card">
          <h2>وضعیت درخواست‌ها</h2>
          <div className="stack-bar" role="img" aria-label={`تأییدشده ${data.requestStatus.approved}، در انتظار ${data.requestStatus.pending}، ردشده ${data.requestStatus.rejected}`}>
            <span className="seg ok" style={{ width: `${(data.requestStatus.approved / total) * 100}%` }} />
            <span className="seg warn" style={{ width: `${(data.requestStatus.pending / total) * 100}%` }} />
            <span className="seg danger" style={{ width: `${(data.requestStatus.rejected / total) * 100}%` }} />
          </div>
          <p className="legend">
            <span><i className="dot ok" />تأییدشده ({faDigits(data.requestStatus.approved)})</span>
            <span><i className="dot warn" />در انتظار ({faDigits(data.requestStatus.pending)})</span>
            <span><i className="dot danger" />ردشده ({faDigits(data.requestStatus.rejected)})</span>
          </p>
          <h2>سهم هر طرح از تعداد درخواست‌ها</h2>
          {data.planShare.length ? <ul className="plain-list">{data.planShare.map((p) => <li key={p.planId}><span>{p.planTitle}</span><strong>{faDigits(p.requestCount)}</strong></li>)}</ul> : <EmptyState title="هنوز درخواستی ثبت نشده است." />}
        </section>
        <section className="card">
          <h2>اعتبار ایجادشده در مقابل تخصیص‌یافته</h2>
          <p className="legend"><span><i className="dot created" />اعتبار ایجادشده</span><span><i className="dot alloc" />تخصیص‌یافته</span></p>
          <div className="bars" aria-label="اعتبار در برابر تخصیص">
            {data.creditVsAllocated.map((c) => (
              <div key={c.groupId} className="bar-row">
                <span className="bar-label">{c.groupTitle}</span>
                <div className="bar"><div className="bar-fill created" style={{ width: `${(c.createdCredit / max) * 100}%` }} title={fmt(c.createdCredit)} /></div>
                <div className="bar"><div className="bar-fill alloc" style={{ width: `${(c.allocated / max) * 100}%` }} title={fmt(c.allocated)} /></div>
              </div>
            ))}
          </div>
        </section>
        <section className="card">
          <h2>تفاهم‌نامه‌های منعقدشده به تفکیک ماه</h2>
          {data.contractsByMonth.length ? <ul className="plain-list">{data.contractsByMonth.map((m) => <li key={m.month}><span>{faDigits(m.month)}: {m.companyNames.join('، ')}</span><strong>{faDigits(m.companyCount)} شرکت</strong></li>)}</ul> : <EmptyState title="تفاهم‌نامه‌ای ثبت نشده است." />}
        </section>
        <section className="card">
          <h2>شرکت‌های حذف‌شده/لغوشده</h2>
          {data.removedCompanies.length ? <ul className="plain-list">{data.removedCompanies.map((c) => <li key={c.companyId}><span>{c.companyName}</span></li>)}</ul> : <p className="muted">شرکت حذف‌شده‌ای وجود ندارد.</p>}
        </section>
      </div>
      <Can perm="facility.dashboard.export">
        <section className="card">
          <h2>گزارش‌های خروجی (CSV)</h2>
          <div className="toolbar">{EXPORTS.map(([r, t]) => <button key={r} type="button" className="btn ghost" onClick={async () => saveDownload(await api.dashboard.export(r))}>{t}</button>)}</div>
        </section>
      </Can>
    </>
  );
}
