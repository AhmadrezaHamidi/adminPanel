import { useState } from 'react';
import { useApi } from '../api/ApiContext';
import type { ChangeLogCategory } from '../api/types';
import { Alert, Can, TableState, saveDownload, useSubmit } from '../components/ui';
import { isoDateTimeToJalali } from '../lib/format';
import { useLoad } from '../lib/useLoad';

const CATEGORY = ['', 'شرکت', 'پرسنل', 'وام', 'کاربر'];

/** تب «گزارش تغییرات» — US-A4، C3، B9، D7. Q16: بازگردانی فعلاً ساخته نمی‌شود (دکمه‌اش نیست). */
export function ChangeLogPage() {
  const api = useApi();
  const [category, setCategory] = useState<ChangeLogCategory | 0>(0);
  const { data, error } = useLoad(() => api.changeLogs.search({ category: category || undefined, pageSize: 100 }), [category]);
  const s = useSubmit();
  return (
    <section className="card">
      <h2>گزارش تغییرات سامانه</h2>
      <div className="toolbar">
        <select aria-label="نوع عملیات" value={category} onChange={(e) => setCategory(Number(e.target.value) as ChangeLogCategory | 0)}>
          <option value={0}>همه انواع عملیات</option><option value={1}>مربوط به شرکت‌ها</option><option value={2}>مربوط به پرسنل</option><option value={3}>مربوط به تخصیص وام</option><option value={4}>مربوط به کاربران</option>
        </select>
        <Can perm="facility.audit.export"><button type="button" className="btn ghost" onClick={async () => saveDownload(await api.changeLogs.export({ category: category || undefined }))}>خروجی اکسل گزارش</button></Can>
      </div>
      <Alert>{error ?? s.error}</Alert>
      <div className="table-wrap">
        <table aria-label="گزارش تغییرات">
          <thead><tr><th>تاریخ و ساعت</th><th>کاربر</th><th>نوع عملیات</th><th>جزئیات</th><th>بازگردانی</th></tr></thead>
          <tbody>
            {data?.items.map((l) => (
              <tr key={l.id}>
                <td>{isoDateTimeToJalali(l.at)}</td><td>{l.user.userName}</td><td>{CATEGORY[l.category]} — {l.action}</td><td className="small">{l.details}</td>
                <td>{l.restoredAt ? 'بازگردانده شد' : '—'}</td>
              </tr>
            ))}
            <TableState cols={5} loading={!data && !error} empty={!!data && !data.items.length} text="رکوردی وجود ندارد." hint="نوع عملیات دیگری را امتحان کنید." />
          </tbody>
        </table>
      </div>
    </section>
  );
}
