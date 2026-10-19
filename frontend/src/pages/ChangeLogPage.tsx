import { useState } from 'react';
import { useApi } from '../api/ApiContext';
import type { ChangeLogCategory } from '../api/types';
import { useAuth } from '../auth/AuthContext';
import { Alert, Can, Pager, saveDownload, useSubmit } from '../components/ui';
import { isoDateTimeToJalali } from '../lib/format';
import { useLoad } from '../lib/useLoad';

const CATEGORY = ['', 'شرکت', 'پرسنل', 'وام', 'کاربر'];

/** عنوان فارسی رویدادهای لاگ امنیتی Identity (بقیه با همان کد نمایش داده می‌شوند). */
const AUDIT_ACTIONS: Record<string, string> = {
  'Login.Succeeded': 'ورود موفق', 'Login.Failed': 'ورود ناموفق', 'Login.Locked': 'قفل موقت ورود', Logout: 'خروج',
  'User.Created': 'تعریف کاربر', 'User.Updated': 'ویرایش کاربر', 'User.Activated': 'فعال‌سازی کاربر', 'User.Deactivated': 'غیرفعال‌سازی کاربر',
  'User.RolesChanged': 'تغییر نقش‌های کاربر', 'User.OverridesChanged': 'تغییر دسترسی کاربر', 'User.PasswordReset': 'بازنشانی رمز',
  'User.PasswordChanged': 'تغییر رمز', 'User.SessionsRevoked': 'بستن نشست‌ها',
  'Role.Created': 'تعریف نقش', 'Role.Updated': 'ویرایش نقش', 'Role.PermissionsChanged': 'تغییر دسترسی نقش', 'Role.Activated': 'فعال‌سازی نقش', 'Role.Deactivated': 'غیرفعال‌سازی نقش',
  'Permission.Updated': 'ویرایش مجوز', 'Permission.Deactivated': 'غیرفعال‌سازی مجوز',
};

/**
 * تب «گزارش تغییرات» — US-A4، C3، B9، D7. Q16: بازگردانی فعلاً ساخته نمی‌شود (دکمه‌اش نیست).
 * دستهٔ «کاربران» از لاگ امنیتی Identity خوانده می‌شود (A12.5)، چون تغییرات کاربر و نقش در Identity ثبت می‌شوند.
 */
export function ChangeLogPage() {
  const { can } = useAuth();
  const api = useApi();
  const [category, setCategory] = useState<ChangeLogCategory | 0>(0);
  // لاگ امنیتی Identity فقط در Mock هست (Identity endpoint ندارد)
  const usersLog = api.users.fullAdmin && can('admin.audit.read');
  return (
    <section className="card">
      <h2>گزارش تغییرات سامانه</h2>
      <div className="toolbar">
        <select aria-label="نوع عملیات" value={category} onChange={(e) => setCategory(Number(e.target.value) as ChangeLogCategory | 0)}>
          <option value={0}>همه انواع عملیات</option><option value={1}>مربوط به شرکت‌ها</option><option value={2}>مربوط به پرسنل</option><option value={3}>مربوط به تخصیص وام</option>
          {usersLog && <option value={4}>مربوط به کاربران</option>}
        </select>
        {category !== 4 && <ExportButton category={category} />}
      </div>
      {category === 4 && usersLog ? <SecurityAuditTable /> : <FacilityLogTable category={category} />}
    </section>
  );
}

function ExportButton({ category }: { category: ChangeLogCategory | 0 }) {
  const api = useApi();
  return (
    <Can perm="facility.audit.export">
      <button type="button" className="btn ghost" onClick={async () => saveDownload(await api.changeLogs.export({ category: category || undefined }))}>خروجی اکسل گزارش</button>
    </Can>
  );
}

function FacilityLogTable({ category }: { category: ChangeLogCategory | 0 }) {
  const api = useApi();
  const [page, setPage] = useState(1);
  const { data, error } = useLoad(() => api.changeLogs.search({ category: category || undefined, page, pageSize: 100 }), [category, page]);
  const s = useSubmit();
  return (
    <>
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
            {data && !data.items.length && <tr><td colSpan={5} className="muted">رکوردی وجود ندارد.</td></tr>}
          </tbody>
        </table>
      </div>
      {data && <Pager page={page} pageSize={data.pageSize} total={data.totalCount} onChange={setPage} />}
    </>
  );
}

function SecurityAuditTable() {
  const api = useApi();
  const [page, setPage] = useState(1);
  const { data, error } = useLoad(() => api.users.securityAudit({ page, pageSize: 50 }), [page]);
  return (
    <>
      <p className="muted">تغییرات کاربران، نقش‌ها و دسترسی‌ها و ورودها از لاگ امنیتی سرویس Identity.</p>
      <Alert>{error}</Alert>
      <div className="table-wrap">
        <table aria-label="لاگ امنیتی کاربران">
          <thead><tr><th>تاریخ و ساعت</th><th>انجام‌دهنده</th><th>عملیات</th><th>هدف</th><th>قبل</th><th>بعد</th></tr></thead>
          <tbody>
            {data?.items.map((a) => (
              <tr key={a.id}>
                <td>{isoDateTimeToJalali(a.at)}</td><td>{a.actorName ?? '—'}</td><td>{AUDIT_ACTIONS[a.action] ?? a.action}</td>
                <td>{a.targetType}{a.targetId ? ` ${a.targetId}` : ''}</td><td className="small mono">{a.before ?? '—'}</td><td className="small mono">{a.after ?? '—'}</td>
              </tr>
            ))}
            {data && !data.items.length && <tr><td colSpan={6} className="muted">رکوردی وجود ندارد.</td></tr>}
          </tbody>
        </table>
      </div>
      {data && <Pager page={page} pageSize={data.pageSize} total={data.totalCount} onChange={setPage} />}
    </>
  );
}
